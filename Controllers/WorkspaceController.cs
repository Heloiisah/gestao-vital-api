using GestaoVital.Models;
using GestaoVital.Entities;
using GestaoVital.Persistence;
using GestaoVital.Forecasting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace GestaoVital.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class WorkspaceController(HospitalDbContext db, SsaConsumptionForecaster forecaster) : ControllerBase
{
    [HttpGet("dashboard/resumo")]
    public async Task<IActionResult> Dashboard([FromQuery]int dias=30)
    {
        dias=new[]{30,90,180,365}.Contains(dias)?dias:30;
        var unit=CurrentUnit(); var now=DateTime.UtcNow; var currentMonth=new DateTime(now.Year,now.Month,1,0,0,0,DateTimeKind.Utc); var monthCount=dias/30; var start=currentMonth.AddMonths(-monthCount);
        var grouped=await db.Movements.AsNoTracking().Where(m=>m.Type=="SAIDA"&&m.Lot.Unit==unit&&m.CreatedAt>=start&&m.CreatedAt<currentMonth).GroupBy(m=>new{m.CreatedAt.Year,m.CreatedAt.Month}).Select(g=>new{g.Key.Year,g.Key.Month,Units=g.Sum(m=>m.Quantity)}).ToListAsync();
        var culture=CultureInfo.GetCultureInfo("pt-BR"); var monthly=Enumerable.Range(0,monthCount).Select(offset=>{var date=start.AddMonths(offset);return new{mes=culture.TextInfo.ToTitleCase(culture.DateTimeFormat.GetAbbreviatedMonthName(date.Month).TrimEnd('.')),unidades=grouped.FirstOrDefault(g=>g.Year==date.Year&&g.Month==date.Month)?.Units??0};}).ToArray();
        var today=DateOnly.FromDateTime(DateTime.Today); var unitLots=db.Lots.Where(l=>l.Unit==unit);
        return Ok(new { medicamentosCadastrados=await db.Medicines.CountAsync(), unidadesEmEstoque=await unitLots.SumAsync(l=>(int?)l.Quantity)??0, estoqueAbaixoDoMinimo=await db.Medicines.CountAsync(m=>unitLots.Where(l=>l.MedicineId==m.Id).Sum(l=>(int?)l.Quantity)<m.Minimum), lotesProximosDaValidade=await unitLots.CountAsync(l=>l.Expiry>=today&&l.Expiry<=today.AddDays(30)), consumoMensal=monthly });
    }

    [HttpGet("alertas")]
    public async Task<IActionResult> Alerts([FromQuery]int limite=10)
    {
        limite=Math.Clamp(limite,1,100); var today=DateOnly.FromDateTime(DateTime.Today); var soon=today.AddDays(30); var unit=CurrentUnit();
        var alerts=await db.Lots.AsNoTracking().Where(l=>l.Unit==unit).Include(l=>l.Medicine).Where(l=>l.Quantity<=l.Medicine.Minimum||l.Expiry<=soon).OrderBy(l=>l.Expiry).ThenBy(l=>l.Quantity).Take(limite).Select(l=>new{id=l.Id.ToString(),titulo=l.Medicine.Name,descricao=l.Expiry<today?"Lote vencido":$"Saldo {l.Quantity}; mínimo {l.Medicine.Minimum}",severidade=l.Expiry<today||l.Quantity==0?"CRITICO":l.Quantity<=l.Medicine.Minimum?"ATENCAO":"INFO",medicamentoId=l.MedicineId.ToString(),loteCodigo=l.Code}).ToListAsync();
        return Ok(new { itens=alerts });
    }

    [HttpGet("usuarios")]
    [Authorize(Policy="gestao")]
    public async Task<IActionResult> Users([FromQuery]int pagina=1,[FromQuery]int tamanho=100)
    {
        pagina=Math.Max(1,pagina); tamanho=Math.Clamp(tamanho,1,100);
        return Ok(new { itens=await db.Users.AsNoTracking().Where(u=>u.Unit==CurrentUnit()).OrderBy(u=>u.Name).Skip((pagina-1)*tamanho).Take(tamanho).Select(u=>new{id=u.Id.ToString(),nome=u.Name,email=u.Email,papel=u.Role,unidade=u.Unit,status=u.Status}).ToListAsync() });
    }

    [HttpPost("usuarios")]
    [Authorize(Policy="gestao")]
    public async Task<IActionResult> Invite(Invite x)
    {
        if (string.IsNullOrWhiteSpace(x.email)||x.papel is not ("farmacia" or "gestao")||x.unidade.Trim()!=CurrentUnit()) return BadRequest();
        if (await db.Users.AnyAsync(u=>u.Email==x.email)) return Conflict();
        var token=Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var user=new AppUser{Name=x.email,Email=x.email,Role=x.papel,Unit=x.unidade,Status="CONVITE_PENDENTE",PasswordHash="",InviteTokenHash=HashInvite(token),InviteExpiresAt=DateTime.UtcNow.AddHours(48)};
        db.Users.Add(user); await db.SaveChangesAsync(); return Created($"/api/v1/usuarios/{user.Id}",new { conviteToken=token, expiraEm=user.InviteExpiresAt });
    }

    [HttpPatch("usuarios/{id:long}")]
    [Authorize(Policy="gestao")]
    public async Task<IActionResult> ChangeRole(long id,RoleChange x)
    {
        if(x.papel is not ("farmacia" or "gestao")) return BadRequest();
        var user=await db.Users.SingleOrDefaultAsync(u=>u.Id==id&&u.Unit==CurrentUnit()); if(user is null)return NotFound(); if(user.Id==CurrentUserId()&&x.papel!="gestao")return Conflict();
        if(user.Role=="gestao"&&x.papel!="gestao"&&user.Status=="ATIVO"&&await db.Users.CountAsync(u=>u.Unit==CurrentUnit()&&u.Role=="gestao"&&u.Status=="ATIVO")<=1)return Conflict(new{erro=new{codigo="ULTIMO_GESTOR",mensagem="A unidade precisa manter ao menos um gestor ativo."}});
        user.Role=x.papel; await db.SaveChangesAsync(); return NoContent();
    }

    [HttpPatch("usuarios/{id:long}/status")]
    [Authorize(Policy="gestao")]
    public async Task<IActionResult> ChangeStatus(long id,StatusChange x)
    {
        if(x.status is not ("ATIVO" or "INATIVO")) return BadRequest();
        var user=await db.Users.SingleOrDefaultAsync(u=>u.Id==id&&u.Unit==CurrentUnit()); if(user is null)return NotFound(); if(user.Id==CurrentUserId()&&x.status!="ATIVO")return Conflict(); if(user.Status=="CONVITE_PENDENTE"&&x.status=="ATIVO")return Conflict(new{erro=new{codigo="CONVITE_NAO_ACEITO",mensagem="A pessoa precisa aceitar o convite e definir uma senha."}});
        if(user.Role=="gestao"&&x.status!="ATIVO"&&user.Status=="ATIVO"&&await db.Users.CountAsync(u=>u.Unit==CurrentUnit()&&u.Role=="gestao"&&u.Status=="ATIVO")<=1)return Conflict(new{erro=new{codigo="ULTIMO_GESTOR",mensagem="A unidade precisa manter ao menos um gestor ativo."}});
        user.Status=x.status; await db.SaveChangesAsync(); return NoContent();
    }

    private static string HashInvite(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    [HttpGet("previsoes/consumo")]
    public async Task<IActionResult> Forecast([FromQuery]int dias=30)
    {
        dias=new[]{30,90,180,365}.Contains(dias)?dias:30;
        var meds=await db.Medicines.AsNoTracking().ToListAsync(); var unit=CurrentUnit();
        var output=new List<object>();
        foreach(var medicine in meds)
        {
            var movements=await db.Movements.AsNoTracking().Where(m=>m.Lot.MedicineId==medicine.Id&&m.Lot.Unit==unit&&m.Type=="SAIDA").OrderBy(m=>m.CreatedAt).Select(m=>new{m.CreatedAt,m.Quantity}).ToListAsync();
            var weeks=movements.GroupBy(m=>m.CreatedAt.Date.AddDays(-(((int)m.CreatedAt.DayOfWeek+6)%7))).ToDictionary(g=>g.Key,g=>(float)g.Sum(x=>x.Quantity));
            var sufficient=weeks.Count>=26 && weeks.Keys.Max()-weeks.Keys.Min()>=TimeSpan.FromDays(175);
            var series=new List<float>();
            if(sufficient){for(var week=weeks.Keys.Min();week<=weeks.Keys.Max();week=week.AddDays(7))series.Add(weeks.GetValueOrDefault(week));}
            ForecastResult? forecast=sufficient?forecaster.Forecast(series,dias):null;
            output.Add(new{medicamentoId=medicine.Id.ToString(),medicamento=medicine.Name,geradoEm=DateTime.UtcNow,horizonteDias=dias,consumoPrevisto=forecast?.Units,unidade=medicine.Unit,confianca=forecast?.Confidence,dadosSuficientes=forecast is not null,metodo=forecast?.Method,observacao=forecast is null?"Histórico insuficiente para previsão confiável.":(string?)null});
        }
        return Ok(output);
    }

    private string CurrentUnit() => User.FindFirst("unit")?.Value ?? "Unidade central";
    private long CurrentUserId() => long.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var id)?id:0;
}

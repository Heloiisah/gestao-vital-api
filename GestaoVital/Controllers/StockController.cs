using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GestaoVital.Models;
using GestaoVital.Entities;
using GestaoVital.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestaoVital.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class StockController(HospitalDbContext db) : ControllerBase
{
    [HttpGet("estoque/lotes")]
    public async Task<IActionResult> Lots() { var unit=CurrentUnit(); return Ok(await db.Lots.AsNoTracking().Where(l=>l.Unit==unit).Include(l => l.Medicine).Select(l => new { id=l.Id.ToString(), medicamentoId=l.MedicineId.ToString(), medicamento=l.Medicine.Name, codigo=l.Code, validade=l.Expiry.ToString("yyyy-MM-dd"), quantidade=l.Quantity, localizacao=l.Location }).ToListAsync()); }

    [HttpPost("estoque/lotes/recebimentos")]
    [Authorize(Policy="farmacia")]
    public async Task<IActionResult> Receive(Receive x, [FromHeader(Name="Idempotency-Key")] string key)
    {
        if (string.IsNullOrWhiteSpace(key) || x.quantidade <= 0 || x.validade < DateOnly.FromDateTime(DateTime.Today)) return BadRequest();
        var requestHash = Hash(x);
        var prior = await db.Idempotencies.FindAsync(key);
        if (prior is not null) return prior.RequestHash == requestHash ? Ok() : Conflict(new { erro = new { codigo="CHAVE_IDEMPOTENCIA_REUTILIZADA", mensagem="A chave foi usada com conteúdo diferente." } });
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await db.Medicines.AnyAsync(m => m.Id == x.medicamentoId)) return NotFound();
        var lot = new StockLot { MedicineId=x.medicamentoId, Code=x.codigo, Expiry=x.validade, Quantity=x.quantidade, Location=x.localizacao, Unit=CurrentUnit() };
        db.Lots.Add(lot);
        db.Movements.Add(new Movement { Lot=lot, Type="ENTRADA", Quantity=x.quantidade, Reason=x.motivo, UserId=CurrentUserId() });
        db.Idempotencies.Add(new Idempotency { Key=key, RequestHash=requestHash });
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return Conflict(new { erro = new { codigo="CONFLITO_IDEMPOTENCIA", mensagem="A operação já foi processada por outra requisição." } }); }
        return Created("/api/v1/estoque/lotes", new { id=lot.Id.ToString() });
    }

    [HttpPost("movimentacoes")]
    [Authorize(Policy="farmacia")]
    public async Task<IActionResult> Record(RecordMovement x, [FromHeader(Name="Idempotency-Key")] string key)
    {
        if (string.IsNullOrWhiteSpace(key) || x.quantidade <= 0 || x.tipo is not ("ENTRADA" or "SAIDA")) return BadRequest();
        var requestHash = Hash(x);
        var prior = await db.Idempotencies.FindAsync(key);
        if (prior is not null) return prior.RequestHash == requestHash ? Ok() : Conflict(new { erro = new { codigo="CHAVE_IDEMPOTENCIA_REUTILIZADA", mensagem="A chave foi usada com conteúdo diferente." } });
        await using var tx = await db.Database.BeginTransactionAsync();
        var lot = await db.Lots.SingleOrDefaultAsync(l => l.Id == x.loteId && l.MedicineId == x.medicamentoId && l.Unit==CurrentUnit());
        if (lot is null) return NotFound();
        if (x.tipo == "SAIDA" && (lot.Expiry < DateOnly.FromDateTime(DateTime.Today) || lot.Quantity < x.quantidade)) return Conflict(new { erro = new { codigo="SALDO_INSUFICIENTE", mensagem="Lote vencido ou saldo insuficiente.", correlacaoId=HttpContext.TraceIdentifier } });
        lot.Quantity += x.tipo == "ENTRADA" ? x.quantidade : -x.quantidade;
        db.Movements.Add(new Movement { Lot=lot, Type=x.tipo, Quantity=x.quantidade, Reason=x.motivo, UserId=CurrentUserId() });
        db.Idempotencies.Add(new Idempotency { Key=key, RequestHash=requestHash });
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict(new { erro = new { codigo="SALDO_CONCORRENTE", mensagem="O saldo mudou durante a operação; consulte o estoque e tente novamente." } }); }
        catch (DbUpdateException) { return Conflict(new { erro = new { codigo="CONFLITO_IDEMPOTENCIA", mensagem="A operação já foi processada por outra requisição." } }); }
        return Created("/api/v1/movimentacoes", new { });
    }

    [HttpGet("movimentacoes")]
    public async Task<IActionResult> Search([FromQuery] int pagina=1, [FromQuery] int tamanho=20, [FromQuery] string? busca=null, [FromQuery] string? tipo=null, [FromQuery] DateOnly? de=null, [FromQuery] DateOnly? ate=null)
    {
        pagina=Math.Max(1,pagina); tamanho=Math.Clamp(tamanho,1,100);
        var q=db.Movements.AsNoTracking().Where(m=>m.Lot.Unit==CurrentUnit()).Include(m=>m.Lot).ThenInclude(l=>l.Medicine).Include(m=>m.User).AsQueryable();
        if(!string.IsNullOrWhiteSpace(busca)) q=q.Where(m=>m.Lot.Medicine.Name.Contains(busca)||m.Reason.Contains(busca));
        if(tipo is not null) q=q.Where(m=>m.Type==tipo);
        if(de.HasValue) q=q.Where(m=>m.CreatedAt>=de.Value.ToDateTime(TimeOnly.MinValue));
        if(ate.HasValue) q=q.Where(m=>m.CreatedAt<ate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var total=await q.CountAsync();
        var rows=await q.OrderByDescending(m=>m.CreatedAt).ThenByDescending(m=>m.Id).Skip((pagina-1)*tamanho).Take(tamanho).Select(m=>new { medicamento=m.Lot.Medicine.Name, tipo=m.Type, quantidade=m.Quantity, registradoEm=m.CreatedAt, registradoPor=new { nome=m.User.Name }, lote=m.Lot.Code, motivo=m.Reason }).ToListAsync();
        return Ok(new { itens=rows, pagina, tamanho, totalItens=total, totalPaginas=(int)Math.Ceiling(total/(double)tamanho) });
    }

    private static string Hash<T>(T request) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request))));

    private long CurrentUserId() => long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 1;
    private string CurrentUnit() => User.FindFirst("unit")?.Value ?? "Unidade central";
}

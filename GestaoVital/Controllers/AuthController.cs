using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GestaoVital.Models;
using GestaoVital.Entities;
using GestaoVital.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GestaoVital.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(HospitalDbContext db, IConfiguration configuration, IWebHostEnvironment environment) : ControllerBase
{
    private const string CookieName = "gestaovital_refresh";

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(Login input, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == input.email && x.Status == "ATIVO", ct);
        if (user is null || !BCrypt.Net.BCrypt.Verify(input.senha, user.PasswordHash)) return Unauthorized();
        return Ok(await IssueSession(user, ct));
    }

    [HttpPost("renovar")]
    [AllowAnonymous]
    public async Task<IActionResult> Renew(CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(CookieName, out var refresh)) return Unauthorized();
        var hash = Hash(refresh);
        var session = await db.RefreshSessions.Include(s => s.User).SingleOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= DateTime.UtcNow || session.User.Status != "ATIVO")
        { DeleteCookie(); return Unauthorized(); }
        session.RevokedAt = DateTime.UtcNow;
        return Ok(await IssueSession(session.User, ct));
    }

    [HttpPost("sair")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (Request.Cookies.TryGetValue(CookieName, out var refresh))
        {
            var session = await db.RefreshSessions.SingleOrDefaultAsync(s => s.TokenHash == Hash(refresh), ct);
            if (session is not null && session.RevokedAt is null) { session.RevokedAt = DateTime.UtcNow; await db.SaveChangesAsync(ct); }
        }
        DeleteCookie(); return NoContent();
    }

    [HttpPost("ativar-convite")]
    [AllowAnonymous]
    public async Task<IActionResult> ActivateInvite(ActivateInvite input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.token) || string.IsNullOrWhiteSpace(input.nome) || input.senha.Length < 12) return BadRequest(new { erro = new { codigo="CONVITE_INVALIDO", mensagem="Informe nome e senha com pelo menos 12 caracteres." } });
        var hash = Hash(input.token);
        var user = await db.Users.SingleOrDefaultAsync(u => u.InviteTokenHash == hash && u.Status == "CONVITE_PENDENTE", ct);
        if (user is null || user.InviteExpiresAt <= DateTime.UtcNow) return Unauthorized(new { erro = new { codigo="CONVITE_EXPIRADO", mensagem="Convite inválido ou expirado." } });
        user.Name = input.nome.Trim(); user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(input.senha); user.Status = "ATIVO"; user.InviteTokenHash = null; user.InviteExpiresAt = null;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<object> IssueSession(AppUser user, CancellationToken ct)
    {
        var accessKey = configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key precisa ser configurada.");
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role), new Claim("unit", user.Unit) };
        var accessToken = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(accessKey)), SecurityAlgorithms.HmacSha256)));
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        db.RefreshSessions.Add(new RefreshSession { UserId = user.Id, TokenHash = Hash(refreshToken), ExpiresAt = DateTime.UtcNow.AddDays(14) });
        await db.SaveChangesAsync(ct);
        Response.Cookies.Append(CookieName, refreshToken, new CookieOptions { HttpOnly=true, Secure=!environment.IsDevelopment(), SameSite=SameSiteMode.Lax, Path="/api/v1/auth", Expires=DateTimeOffset.UtcNow.AddDays(14), IsEssential=true });
        return new { accessToken, usuario = new { id=user.Id.ToString(), name=user.Name, email=user.Email, role=user.Role, hospital="Hospital Gestão Vital", unit=user.Unit } };
    }

    private void DeleteCookie() => Response.Cookies.Delete(CookieName, new CookieOptions { HttpOnly=true, Secure=!environment.IsDevelopment(), SameSite=SameSiteMode.Lax, Path="/api/v1/auth" });
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

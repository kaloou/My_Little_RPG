using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Dtos;
using MyLittleRPG.Api.Models;
using MyLittleRPG.Api.Services;
using MySqlConnector;

namespace MyLittleRPG.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(ApplicationDbContext context) : ControllerBase
{
    public const string LimiteTentatives = "tentatives";
    static readonly PasswordHasher<Utilisateur> hasher = new();

    [HttpPost("register")]
    [EnableRateLimiting(LimiteTentatives)]
    public async Task<ActionResult<SessionDto>> Register(InscriptionDto dto)
    {
        var (x, y) = Monde.PointDeDepart();
        var pseudo = dto.Pseudo.Trim();
        var utilisateur = new Utilisateur
        {
            Email = NormaliserEmail(dto.Email),
            Pseudo = pseudo,
            Personnage = new Personnage { Nom = pseudo, PositionX = x, PositionY = y, DomicileX = x, DomicileY = y },
        };
        utilisateur.MotDePasse = hasher.HashPassword(utilisateur, dto.MotDePasse);
        context.Utilisateurs.Add(utilisateur);

        // L'index unique sur Email tranche, même si deux inscriptions arrivent en même temps.
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            return Conflict("Ce courriel est déjà utilisé.");
        }

        return StatusCode(StatusCodes.Status201Created, new SessionDto(Sessions.Creer(utilisateur.UtilisateurId)));
    }

    [HttpPost("login")]
    [EnableRateLimiting(LimiteTentatives)]
    public async Task<ActionResult<SessionDto>> Login(ConnexionDto dto)
    {
        var email = NormaliserEmail(dto.Email);
        var utilisateur = await context.Utilisateurs.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);
        if (utilisateur == null || hasher.VerifyHashedPassword(utilisateur, utilisateur.MotDePasse, dto.MotDePasse) == PasswordVerificationResult.Failed)
            return Unauthorized("Courriel ou mot de passe invalide.");

        return new SessionDto(Sessions.Creer(utilisateur.UtilisateurId));
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Sessions.Supprimer(Request);
        return NoContent();
    }

    static string NormaliserEmail(string email) => email.Trim().ToLowerInvariant();
}

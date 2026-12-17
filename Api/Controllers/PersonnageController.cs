using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Dtos;
using MyLittleRPG.Api.Models;
using MyLittleRPG.Api.Services;

namespace MyLittleRPG.Api.Controllers;

[ApiController]
[Route("api/personnage")]
public class PersonnageController(ApplicationDbContext context) : ControllerBase
{
    const int RayonVoisines = 1; // 3x3 autour du personnage

    // Infos du personnage connecté + les tuiles adjacentes (chargement à la connexion).
    [HttpGet("moi")]
    public async Task<ActionResult<GrilleDto>> Moi()
    {
        var perso = await Sessions.Personnage(Request, context);
        if (perso == null) return Unauthorized(Sessions.ConnexionRequise);

        var tuiles = await Monde.Zone(context, perso.PositionX, perso.PositionY, RayonVoisines).AsNoTracking().ToListAsync();
        return new GrilleDto(PersonnageDto.De(perso), tuiles.ConvertAll(TuileDto.De));
    }

    [HttpPut("deplacer")]
    public async Task<ActionResult<ResultatDeplacementDto>> Deplacer(DeplacementDto dto)
    {
        var perso = await Sessions.Personnage(Request, context);
        if (perso == null) return Unauthorized(Sessions.ConnexionRequise);
        if (Monde.Distance((dto.X, dto.Y), (perso.PositionX, perso.PositionY)) != 1)
            return BadRequest("On ne peut se déplacer que d'une case adjacente (haut, bas, gauche, droite).");

        // Le 5x5 actuel contient la destination ET ses 8 voisines : une seule lecture pour tout le déplacement.
        var tuiles = await Monde.Zone(context, perso.PositionX, perso.PositionY, Monde.RayonVision).ToListAsync();
        var destination = tuiles.Find(t => t.PositionX == dto.X && t.PositionY == dto.Y);
        if (destination == null) return NotFound("Tuile de destination inexistante.");
        if (!destination.Traversable) return BadRequest($"La tuile {destination.Type} n'est pas traversable.");

        var combat = destination.Monstre == null ? null : Combat.Resoudre(
            perso, destination.Monstre, Combat.FacteurAleatoire(), Combat.FacteurAleatoire());
        if (combat == null || combat.Issue == IssueCombat.VICTOIRE) Entrer(perso, destination);
        else if (combat.Issue == IssueCombat.DEFAITE) RetournerAuDomicile(perso);

        try { await context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("La situation a changé entre-temps (autre joueur ou autre onglet), réessayez.");
        }

        if (combat?.Issue == IssueCombat.VICTOIRE) await Monde.Repeupler(context);
        if (combat?.Issue == IssueCombat.DEFAITE)
            tuiles = await Monde.Zone(context, perso.PositionX, perso.PositionY, RayonVoisines).ToListAsync();

        var voisines = tuiles.Where(t => Math.Abs(t.PositionX - perso.PositionX) <= RayonVoisines
            && Math.Abs(t.PositionY - perso.PositionY) <= RayonVoisines);
        return new ResultatDeplacementDto(combat, PersonnageDto.De(perso), voisines.Select(TuileDto.De).ToList());
    }

    static void Entrer(Personnage perso, Tuile tuile)
    {
        tuile.Monstre = null; // vaincu : EF supprime l'instance à la sauvegarde
        tuile.NbVisites++;
        (perso.PositionX, perso.PositionY) = (tuile.PositionX, tuile.PositionY);
        if (tuile.Type == TypeTuile.VILLE) (perso.DomicileX, perso.DomicileY) = (tuile.PositionX, tuile.PositionY);
    }

    static void RetournerAuDomicile(Personnage perso) =>
        (perso.PositionX, perso.PositionY) = perso is { DomicileX: { } x, DomicileY: { } y }
            ? (x, y)
            : Monde.VilleProche(perso.PositionX, perso.PositionY);
}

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
    async Task<Personnage?> MonPersonnage() =>
        Sessions.UtilisateurId(Request) is { } id
            ? await context.Personnages.FirstOrDefaultAsync(p => p.UtilisateurId == id)
            : null;

    // Infos du personnage connecté + les tuiles adjacentes déjà explorées (chargement à la connexion).
    [HttpGet("moi")]
    public async Task<IActionResult> Moi()
    {
        var perso = await MonPersonnage();
        if (perso == null) return Unauthorized("Connexion requise.");
        var voisines = await Monde.Zone(context, perso.PositionX, perso.PositionY, 1);
        await context.SaveChangesAsync();
        return Ok(new GrilleDto(PersonnageDto.De(perso), voisines.ConvertAll(TuileDto.De)));
    }

    [HttpPut("deplacer")]
    public async Task<IActionResult> Deplacer(DeplacementDto dto)
    {
        var perso = await MonPersonnage();
        if (perso == null) return Unauthorized("Connexion requise.");
        if (perso.PointsVie <= 0) return BadRequest("Votre personnage est K.O.");
        if (!Monde.DansLeMonde(dto.X, dto.Y)) return BadRequest("Destination hors du monde.");
        if (Math.Abs(dto.X - perso.PositionX) + Math.Abs(dto.Y - perso.PositionY) != 1)
            return BadRequest("On ne peut se déplacer que d'une case adjacente (haut, bas, gauche, droite).");

        var destination = await context.Tuiles
            .Include(t => t.Monstre!.Monstre)
            .FirstOrDefaultAsync(t => t.PositionX == dto.X && t.PositionY == dto.Y);
        if (destination == null) return NotFound("Tuile de destination inexistante.");
        if (!destination.Traversable) return BadRequest($"La tuile {destination.Type} n'est pas traversable.");

        ResultatCombat? combat = null;
        if (destination.Monstre is { } monstre)
        {
            combat = Combat.Resoudre(perso, monstre, Combat.FacteurAleatoire(), Combat.FacteurAleatoire());
            if (combat.Issue == IssueCombat.VICTOIRE) context.InstancesMonstres.Remove(monstre);
        }

        if (combat == null || combat.Issue == IssueCombat.VICTOIRE)
        {
            perso.PositionX = dto.X;
            perso.PositionY = dto.Y;
            destination.NbVisites++;
            if (destination.Type == TypeTuile.VILLE) (perso.DomicileX, perso.DomicileY) = (dto.X, dto.Y);
        }
        else if (combat.Issue == IssueCombat.DEFAITE)
        {
            (perso.PositionX, perso.PositionY) = perso is { DomicileX: { } x, DomicileY: { } y }
                ? (x, y)
                : await Monde.VilleProche(context, perso.PositionX, perso.PositionY);
        }

        try { await context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Un autre joueur vient d'attaquer ce monstre, réessayez.");
        }
        if (combat?.Issue == IssueCombat.VICTOIRE) await Monde.Repeupler(context);

        // Exploration automatique des 8 voisines : une seule requête, renvoyées avec la réponse.
        var voisines = await Monde.Zone(context, perso.PositionX, perso.PositionY, 1);
        await context.SaveChangesAsync();
        return Ok(new ResultatDeplacementDto(combat, PersonnageDto.De(perso), voisines.ConvertAll(TuileDto.De)));
    }
}

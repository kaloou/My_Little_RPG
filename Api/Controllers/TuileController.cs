using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Dtos;
using MyLittleRPG.Api.Services;

namespace MyLittleRPG.Api.Controllers;

[ApiController]
[Route("api/tuile")]
public class TuileController(ApplicationDbContext context) : ControllerBase
{
    // Exploration : seulement pour un joueur connecté, dans son rayon de vision.
    [HttpGet("{x}/{y}")]
    public async Task<ActionResult<TuileDto>> Explorer(
        [Range(0, Monde.CoordonneeMax, ErrorMessage = Monde.HorsDuMonde)] int x,
        [Range(0, Monde.CoordonneeMax, ErrorMessage = Monde.HorsDuMonde)] int y)
    {
        var perso = await Sessions.Personnage(Request, context);
        if (perso == null) return Unauthorized(Sessions.ConnexionRequise);
        if (Math.Abs(x - perso.PositionX) > Monde.RayonVision || Math.Abs(y - perso.PositionY) > Monde.RayonVision)
            return StatusCode(StatusCodes.Status403Forbidden, "Hors du rayon de vision (5x5).");

        var tuile = await Monde.Zone(context, x, y, 0).AsNoTracking().FirstOrDefaultAsync();
        return tuile == null ? NotFound("Tuile inexistante.") : TuileDto.De(tuile);
    }
}

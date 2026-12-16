using Microsoft.AspNetCore.Mvc;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Dtos;
using MyLittleRPG.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace MyLittleRPG.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TuileController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public TuileController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("{x}/{y}")]
        public async Task<ActionResult<TuileDto>> GetOrGenerate(int x, int y)
        {
            if (await Refus(x, y, 0) is { } refus) return refus;

            var tuiles = await Monde.Zone(_context, x, y, 0);
            await _context.SaveChangesAsync();
            return TuileDto.De(tuiles[0]);
        }

        [HttpGet]
        public async Task<ActionResult<List<TuileDto>>> GetZone([FromQuery] int centreX, [FromQuery] int centreY, [FromQuery] int rayon)
        {
            if (await Refus(centreX, centreY, rayon) is { } refus) return refus;

            var tuiles = await Monde.Zone(_context, centreX, centreY, rayon);
            await _context.SaveChangesAsync();
            return tuiles.ConvertAll(TuileDto.De);
        }

        [HttpGet("populaires")]
        public async Task<ActionResult<List<TuileDto>>> GetMostPopular()
        {
            var tuiles = await _context.Tuiles
                .Include(t => t.Monstre!.Monstre)
                .OrderByDescending(t => t.NbVisites)
                .Take(5)
                .ToListAsync();

            return tuiles.ConvertAll(TuileDto.De);
        }

        // Exploration : seulement pour un joueur connecté, dans son rayon de vision (5x5).
        private async Task<ActionResult?> Refus(int x, int y, int rayon)
        {
            if (!Monde.DansLeMonde(x, y))
                return BadRequest("Coordonnées hors des limites du monde (0-49).");

            var userId = Sessions.UtilisateurId(Request);
            if (userId == null) return Unauthorized("Connexion requise pour explorer.");
            var perso = await _context.Personnages.FirstAsync(p => p.UtilisateurId == userId);
            if (rayon is < 0 or > 2 || Math.Abs(x - perso.PositionX) + rayon > 2 || Math.Abs(y - perso.PositionY) + rayon > 2)
                return BadRequest("Hors du rayon de vision (5x5).");

            return null;
        }
    }
}

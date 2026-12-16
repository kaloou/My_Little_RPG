using Microsoft.EntityFrameworkCore;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Models;

namespace MyLittleRPG.Api.Services;

public static class Monde
{
    public const int Max = 49;
    const int MaxMonstres = 300;
    static readonly SemaphoreSlim verrouRepeuplement = new(1);

    public static bool DansLeMonde(int x, int y) => x is >= 0 and <= Max && y is >= 0 and <= Max;

    // Charge (ou génère) en UNE requête toutes les tuiles du carré centré en (cx, cy).
    // Sert à l'exploration automatique des 8 voisines au lieu de faire 8 requêtes.
    public static async Task<List<Tuile>> Zone(ApplicationDbContext context, int cx, int cy, int rayon)
    {
        int xMin = Math.Max(0, cx - rayon), xMax = Math.Min(Max, cx + rayon);
        int yMin = Math.Max(0, cy - rayon), yMax = Math.Min(Max, cy + rayon);

        var tuiles = await context.Tuiles
            .Include(t => t.Monstre!.Monstre)
            .Where(t => t.PositionX >= xMin && t.PositionX <= xMax && t.PositionY >= yMin && t.PositionY <= yMax)
            .ToListAsync();

        for (int x = xMin; x <= xMax; x++)
            for (int y = yMin; y <= yMax; y++)
                if (!tuiles.Any(t => t.PositionX == x && t.PositionY == y))
                {
                    var t = MapGenerator.TuileGenerator(x, y);
                    context.Tuiles.Add(t);
                    tuiles.Add(t);
                }

        return tuiles;
    }

    // Au démarrage : toute la carte doit exister pour placer les monstres et trouver les villes.
    public static async Task Initialiser(ApplicationDbContext context)
    {
        await Zone(context, 0, 0, Max);
        await context.SaveChangesAsync();
        await Repeupler(context);
    }

    // Remet la carte à 300 monstres dès qu'au moins 10 ont été vaincus.
    public static async Task Repeupler(ApplicationDbContext context)
    {
        // Limite : verrou valable pour une seule instance de l'API, à revoir si on en déploie plusieurs.
        await verrouRepeuplement.WaitAsync();
        try
        {
            int nombre = await context.InstancesMonstres.CountAsync();
            if (nombre > MaxMonstres - 10) return;

            var monstres = await context.Pokemons.ToListAsync();
            if (monstres.Count == 0) return; // POST /api/pokemon/import n'a pas encore été fait

            var villes = await Villes(context);
            var libres = await context.Tuiles
                .Where(t => t.PositionX >= 0 && t.PositionX <= Max && t.PositionY >= 0 && t.PositionY <= Max
                    && t.Traversable && t.Type != TypeTuile.VILLE && t.Monstre == null
                    && !context.Personnages.Any(p => p.PositionX == t.PositionX && p.PositionY == t.PositionY))
                .Select(t => new { t.PositionX, t.PositionY })
                .ToListAsync();

            foreach (var t in libres.OrderBy(_ => Random.Shared.Next()).Take(MaxMonstres - nombre))
            {
                var monstre = monstres[Random.Shared.Next(monstres.Count)];
                int niveau = villes.Min(v => Distance(v, (t.PositionX, t.PositionY)));
                context.InstancesMonstres.Add(new InstanceMonstre
                {
                    PositionX = t.PositionX,
                    PositionY = t.PositionY,
                    Monstre = monstre,
                    Niveau = niveau,
                    PointsVieMax = monstre.HpBase + niveau,
                    PointsVieActuels = monstre.HpBase + niveau,
                });
            }
            await context.SaveChangesAsync();
        }
        finally { verrouRepeuplement.Release(); }
    }

    static int Distance((int x, int y) a, (int x, int y) b) => Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y);

    static async Task<List<(int x, int y)>> Villes(ApplicationDbContext context) =>
        (await context.Tuiles
            .Where(t => t.Type == TypeTuile.VILLE
                && t.PositionX >= 0 && t.PositionX <= Max && t.PositionY >= 0 && t.PositionY <= Max)
            .Select(t => new { t.PositionX, t.PositionY })
            .ToListAsync())
        .ConvertAll(t => (t.PositionX, t.PositionY));

    public static async Task<(int x, int y)> VilleProche(ApplicationDbContext context, int x, int y) =>
        (await Villes(context)).MinBy(v => Distance(v, (x, y)));

    // Position de départ : une ville au hasard, donc jamais sur un monstre.
    public static async Task<(int x, int y)> PointDeDepart(ApplicationDbContext context)
    {
        var villes = await Villes(context);
        return villes[Random.Shared.Next(villes.Count)];
    }
}

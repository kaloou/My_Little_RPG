using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Models;

namespace MyLittleRPG.Api.Services;

public static class Monde
{
    public const int CoordonneeMax = 49;
    public const int RayonVision = 2; // 5x5
    public const string HorsDuMonde = "Coordonnées hors du monde (0 à 49).";
    const int MaxMonstres = 300;
    const int MonstresVaincusAvantRepeuplement = 10;

    static readonly SemaphoreSlim verrouRepeuplement = new(1);
    static List<(int x, int y)> villes = []; // la carte ne change plus après Initialiser

    static IQueryable<Tuile> TuilesDuMonde(ApplicationDbContext context) =>
        context.Tuiles.Where(t => t.PositionX >= 0 && t.PositionX <= CoordonneeMax && t.PositionY >= 0 && t.PositionY <= CoordonneeMax);

    // Les tuiles du carré centré en (cx, cy), avec leurs monstres, en UNE requête.
    public static IQueryable<Tuile> Zone(ApplicationDbContext context, int cx, int cy, int rayon) =>
        TuilesDuMonde(context)
            .Include(t => t.Monstre!.Monstre)
            .Where(t => t.PositionX >= cx - rayon && t.PositionX <= cx + rayon && t.PositionY >= cy - rayon && t.PositionY <= cy + rayon);

    // Au démarrage : toute la carte doit exister pour placer les monstres et trouver les villes.
    public static async Task Initialiser(ApplicationDbContext context)
    {
        await ImporterPokemons(context);
        await GenererCarte(context);
        await Repeupler(context);
    }

    static async Task ImporterPokemons(ApplicationDbContext context)
    {
        if (await context.Pokemons.AnyAsync()) return;

        await using var fichier = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "pokemons.json"));
        context.Pokemons.AddRange((await JsonSerializer.DeserializeAsync<List<Pokemon>>(fichier, JsonSerializerOptions.Web))!);
        await context.SaveChangesAsync();
    }

    // Complète les tuiles manquantes et retient la position des villes.
    static async Task GenererCarte(ApplicationDbContext context)
    {
        var types = await TuilesDuMonde(context)
            .Select(t => new { t.PositionX, t.PositionY, t.Type })
            .ToDictionaryAsync(t => (x: t.PositionX, y: t.PositionY), t => t.Type);

        for (int x = 0; x <= CoordonneeMax; x++)
            for (int y = 0; y <= CoordonneeMax; y++)
                if (types.TryAdd((x, y), TypeAleatoire()))
                    context.Tuiles.Add(new Tuile(x, y, types[(x, y)]));

        await context.SaveChangesAsync();
        villes = types.Where(t => t.Value == TypeTuile.VILLE).Select(t => t.Key).ToList();
    }

    // Seuils cumulés sur 100 : herbe 20 %, eau 10 %, montagne 15 %, forêt 15 %, ville 5 %, route 35 %.
    static TypeTuile TypeAleatoire() => Random.Shared.Next(100) switch
    {
        < 20 => TypeTuile.HERBE,
        < 30 => TypeTuile.EAU,
        < 45 => TypeTuile.MONTAGNE,
        < 60 => TypeTuile.FORET,
        < 65 => TypeTuile.VILLE,
        _ => TypeTuile.ROUTE,
    };

    // Remet la carte à 300 monstres dès qu'au moins 10 ont été vaincus.
    public static async Task Repeupler(ApplicationDbContext context)
    {
        // shortcut: verrou valable pour une seule instance de l'API, à revoir si on en déploie plusieurs.
        await verrouRepeuplement.WaitAsync();
        try
        {
            int nombre = await context.InstancesMonstres.CountAsync();
            if (nombre > MaxMonstres - MonstresVaincusAvantRepeuplement) return;

            var monstres = await context.Pokemons.ToListAsync();
            // Le tirage se fait dans la BD : elle ne renvoie que les tuiles à peupler.
            var tuilesLibres = await TuilesDuMonde(context)
                .Where(t => t.Traversable && t.Type != TypeTuile.VILLE && t.Monstre == null
                    && !context.Personnages.Any(p => p.PositionX == t.PositionX && p.PositionY == t.PositionY))
                .OrderBy(_ => EF.Functions.Random())
                .Take(MaxMonstres - nombre)
                .Select(t => new { t.PositionX, t.PositionY })
                .ToListAsync();

            foreach (var tuile in tuilesLibres)
            {
                var monstre = monstres[Random.Shared.Next(monstres.Count)];
                int niveau = villes.Min(v => Distance(v, (tuile.PositionX, tuile.PositionY)));
                context.InstancesMonstres.Add(new InstanceMonstre
                {
                    PositionX = tuile.PositionX,
                    PositionY = tuile.PositionY,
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

    public static int Distance((int x, int y) a, (int x, int y) b) => Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y);

    public static (int x, int y) VilleProche(int x, int y) => villes.MinBy(v => Distance(v, (x, y)));

    // Position de départ : une ville au hasard, donc jamais sur un monstre.
    public static (int x, int y) PointDeDepart() => villes[Random.Shared.Next(villes.Count)];
}

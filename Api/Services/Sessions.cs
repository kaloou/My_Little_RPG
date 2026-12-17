using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Models;

namespace MyLittleRPG.Api.Services;

// shortcut: jetons opaques en mémoire (perdus au redémarrage de l'API), à remplacer par JWT + refresh token quand l'étape le demandera.
public static class Sessions
{
    public const string ConnexionRequise = "Connexion requise.";
    static readonly TimeSpan dureeDeVie = TimeSpan.FromHours(4);
    static readonly MemoryCache jetons = new(new MemoryCacheOptions()); // oublie seul les jetons expirés

    public static string Creer(int utilisateurId)
    {
        var jeton = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        jetons.Set(jeton, utilisateurId, dureeDeVie);
        return jeton;
    }

    static string? Jeton(HttpRequest requete)
    {
        var entete = requete.Headers.Authorization.ToString();
        return entete.StartsWith("Bearer ") ? entete["Bearer ".Length..] : null;
    }

    public static int? UtilisateurId(HttpRequest requete) =>
        Jeton(requete) is { } jeton && jetons.TryGetValue(jeton, out int id) ? id : null;

    // Le personnage du joueur connecté, ou null (sans toucher à la BD) si le jeton est invalide.
    public static async Task<Personnage?> Personnage(HttpRequest requete, ApplicationDbContext context) =>
        UtilisateurId(requete) is { } id
            ? await context.Personnages.FirstOrDefaultAsync(p => p.UtilisateurId == id)
            : null;

    public static void Supprimer(HttpRequest requete)
    {
        if (Jeton(requete) is { } jeton) jetons.Remove(jeton);
    }
}

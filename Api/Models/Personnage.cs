using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MyLittleRPG.Api.Models;

[Index(nameof(UtilisateurId), IsUnique = true)] // un personnage par compte
public class Personnage
{
    public int PersonnageId { get; set; }
    public string Nom { get; set; } = "";
    public int Niveau { get; set; } = 1;
    public int Experience { get; set; }
    // ConcurrencyCheck : deux requêtes simultanées du même joueur ne doivent pas s'écraser.
    [ConcurrencyCheck] public int PointsVie { get; set; } = 100;
    public int PointsVieMax { get; set; } = 100;
    public int Force { get; set; } = 15;
    public int Defense { get; set; } = 10;
    [ConcurrencyCheck] public int PositionX { get; set; }
    [ConcurrencyCheck] public int PositionY { get; set; }
    // Dernière ville visitée ; null tant qu'aucune ne l'a été.
    public int? DomicileX { get; set; }
    public int? DomicileY { get; set; }
    public int UtilisateurId { get; set; }
    public Utilisateur? Utilisateur { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}

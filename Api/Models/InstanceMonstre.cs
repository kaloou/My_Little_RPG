using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MyLittleRPG.Api.Models;

// Un monstre précis sur la carte : au plus un par tuile (même clé que Tuile).
[PrimaryKey(nameof(PositionX), nameof(PositionY))]
public class InstanceMonstre
{
    public int PositionX { get; set; }
    public int PositionY { get; set; }
    public int MonstreId { get; set; }
    public Pokemon Monstre { get; set; } = null!;
    public int Niveau { get; set; }
    public int PointsVieMax { get; set; }
    [ConcurrencyCheck] public int PointsVieActuels { get; set; } // deux joueurs peuvent l'attaquer en même temps

    public int Force => Monstre.ForceBase + Niveau;
    public int Defense => Monstre.DefenseBase + Niveau;
    public int ExperienceDonnee => Monstre.ExperienceBase + Niveau * 10;
}

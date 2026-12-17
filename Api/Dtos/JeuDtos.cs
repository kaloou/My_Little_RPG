using System.ComponentModel.DataAnnotations;
using MyLittleRPG.Api.Models;
using MyLittleRPG.Api.Services;

namespace MyLittleRPG.Api.Dtos;

public record DeplacementDto(
    [Range(0, Monde.CoordonneeMax, ErrorMessage = Monde.HorsDuMonde)] int X,
    [Range(0, Monde.CoordonneeMax, ErrorMessage = Monde.HorsDuMonde)] int Y);

public record InstanceMonstreDto(
    int MonstreId, string Nom, string SpriteUrl, string Type1, string? Type2, int Niveau,
    int PointsVieActuels, int PointsVieMax, int Force, int Defense, int ExperienceDonnee)
{
    public static InstanceMonstreDto De(InstanceMonstre m) => new(
        m.MonstreId, m.Monstre.Nom, m.Monstre.URL, m.Monstre.Type1, m.Monstre.Type2, m.Niveau,
        m.PointsVieActuels, m.PointsVieMax, m.Force, m.Defense, m.ExperienceDonnee);
}

public record TuileDto(
    int PositionX, int PositionY, TypeTuile Type, string ImageUrl, bool Traversable, int NbVisites,
    InstanceMonstreDto? Monstre)
{
    public static TuileDto De(Tuile t) => new(
        t.PositionX, t.PositionY, t.Type, t.ImageUrl, t.Traversable, t.NbVisites,
        t.Monstre == null ? null : InstanceMonstreDto.De(t.Monstre));
}

public record PersonnageDto(
    string Nom, int Niveau, int Experience, int ExperienceRequise,
    int PointsVie, int PointsVieMax, int Force, int Defense,
    int PositionX, int PositionY, int? DomicileX, int? DomicileY)
{
    public static PersonnageDto De(Personnage p) => new(
        p.Nom, p.Niveau, p.Experience, Combat.ExperienceRequise(p.Niveau),
        p.PointsVie, p.PointsVieMax, p.Force, p.Defense,
        p.PositionX, p.PositionY, p.DomicileX, p.DomicileY);
}

// Le personnage et les tuiles qui l'entourent (3x3).
public record GrilleDto(PersonnageDto Personnage, List<TuileDto> Tuiles);

// Combat est null si la destination était libre.
public record ResultatDeplacementDto(ResultatCombat? Combat, PersonnageDto Personnage, List<TuileDto> Tuiles)
    : GrilleDto(Personnage, Tuiles);

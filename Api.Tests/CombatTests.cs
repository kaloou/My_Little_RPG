using MyLittleRPG.Api.Models;
using MyLittleRPG.Api.Services;
using Xunit;

namespace MyLittleRPG.Api.Tests;

public class CombatTests
{
    // Monstre niveau 2 : force 12, défense 7, 30 XP + base 10.
    static InstanceMonstre Monstre(int pv) => new()
    {
        Niveau = 2, PointsVieMax = 22, PointsVieActuels = pv,
        Monstre = new Pokemon { ForceBase = 10, DefenseBase = 5, HpBase = 20, ExperienceBase = 10 },
    };

    static Personnage Joueur(int pv = 100) => new() { Force = 15, Defense = 10, PointsVie = pv };

    [Theory]
    [InlineData(15, 7, 1.0, 8)]
    [InlineData(15, 7, 1.25, 10)]
    [InlineData(10, 9, 0.8, 1)]
    [InlineData(10, 10, 1.25, 0)]
    [InlineData(5, 10, 1.0, 0)]
    public void Degats_SuitLaFormuleSansDevenirNegatif(int force, int defense, double facteur, int attendu) =>
        Assert.Equal(attendu, Combat.Degats(force, defense, facteur));

    [Fact]
    public void Indecis_LesDeuxPerdentDesPv()
    {
        var (j, m) = (Joueur(), Monstre(22));
        Assert.Equal(IssueCombat.INDECIS, Combat.Resoudre(j, m, 1, 1).Issue);
        Assert.Equal((98, 14), (j.PointsVie, m.PointsVieActuels));
    }

    [Fact]
    public void Victoire_DonneExperience()
    {
        var j = Joueur();
        var r = Combat.Resoudre(j, Monstre(8), 1, 1);
        Assert.Equal((IssueCombat.VICTOIRE, 30, 0), (r.Issue, r.ExperienceGagnee, r.NiveauxGagnes));
        Assert.Equal((30, 98), (j.Experience, j.PointsVie));
    }

    [Fact]
    public void Defaite_RestaureLeJoueurEtGardeLesPvDuMonstre()
    {
        var (j, m) = (Joueur(2), Monstre(22));
        Assert.Equal(IssueCombat.DEFAITE, Combat.Resoudre(j, m, 1, 1).Issue);
        Assert.Equal((100, 14), (j.PointsVie, m.PointsVieActuels));
    }

    [Fact]
    public void DoubleKo_LeJoueurGagneAvecUnPv()
    {
        var j = Joueur(2);
        Assert.Equal(IssueCombat.VICTOIRE, Combat.Resoudre(j, Monstre(8), 1, 1).Issue);
        Assert.Equal(1, j.PointsVie);
    }

    [Fact]
    public void GainDeNiveau_AugmenteLesStatsEtConserveLeSurplus()
    {
        var j = Joueur(50);
        j.Experience = 90;
        Assert.Equal(1, Combat.Resoudre(j, Monstre(8), 1, 1).NiveauxGagnes);
        Assert.Equal((2, 20, 16, 11, 101, 101), (j.Niveau, j.Experience, j.Force, j.Defense, j.PointsVieMax, j.PointsVie));
    }
}

using MyLittleRPG.Api.Models;

namespace MyLittleRPG.Api.Services;

public enum IssueCombat { VICTOIRE, INDECIS, DEFAITE }

public record ResultatCombat(
    IssueCombat Issue, int DegatsAuMonstre, int DegatsAuJoueur, int ExperienceGagnee = 0, int NiveauxGagnes = 0);

// Règles pures, sans base de données. Le simulateur du site web reprend les mêmes formules.
public static class Combat
{
    const double FacteurMin = 0.8, FacteurMax = 1.25;

    public static double FacteurAleatoire() => FacteurMin + Random.Shared.NextDouble() * (FacteurMax - FacteurMin);

    public static int Degats(int force, int defense, double facteur) =>
        Math.Max(0, (int)Math.Round((force - defense) * facteur, MidpointRounding.AwayFromZero));

    public static int ExperienceRequise(int niveau) => niveau * 100;

    // Applique un échange de coups simultané au joueur et au monstre.
    public static ResultatCombat Resoudre(Personnage joueur, InstanceMonstre monstre, double facteurJoueur, double facteurMonstre)
    {
        int auMonstre = Degats(joueur.Force, monstre.Defense, facteurJoueur);
        int auJoueur = Degats(monstre.Force, joueur.Defense, facteurMonstre);
        monstre.PointsVieActuels -= auMonstre;
        joueur.PointsVie -= auJoueur;

        if (monstre.PointsVieActuels <= 0)
        {
            joueur.PointsVie = Math.Max(1, joueur.PointsVie); // double K.O. : le joueur l'emporte de justesse
            int niveaux = GagnerExperience(joueur, monstre.ExperienceDonnee);
            return new(IssueCombat.VICTOIRE, auMonstre, auJoueur, monstre.ExperienceDonnee, niveaux);
        }
        if (joueur.PointsVie <= 0)
        {
            joueur.PointsVie = joueur.PointsVieMax;
            return new(IssueCombat.DEFAITE, auMonstre, auJoueur);
        }
        return new(IssueCombat.INDECIS, auMonstre, auJoueur);
    }

    static int GagnerExperience(Personnage joueur, int experience)
    {
        int avant = joueur.Niveau;
        joueur.Experience += experience;
        while (joueur.Experience >= ExperienceRequise(joueur.Niveau))
        {
            joueur.Experience -= ExperienceRequise(joueur.Niveau);
            joueur.Niveau++;
            joueur.Force++;
            joueur.Defense++;
            joueur.PointsVieMax++;
            joueur.PointsVie = joueur.PointsVieMax;
        }
        return joueur.Niveau - avant;
    }
}

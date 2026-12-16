// ============================================================================
// Exemples de DTO pour le système de combat - Étape 5
// ============================================================================

// DTO pour la connexion
public class LoginDTO()
{
	public string email;
	public string password;
}


// DTO pour représenter un monstre instancié sur la carte
public class InstanceMonstreDto
{
    public int Id { get; set; }
    public int MonstreId { get; set; }
    public string Nom { get; set; }
    public string SpriteUrl { get; set; }
    public int Niveau { get; set; }
    
    // Position sur la carte
    public int X { get; set; }
    public int Y { get; set; }
    
    // Statistiques calculées du monstre
    public int PointsVieActuels { get; set; }
    public int PointsVieMax { get; set; }
    public int Attaque { get; set; }
    public int Defense { get; set; }
    public int Vitesse { get; set; }
    
    // Informations supplémentaires
    public int ExperienceDonnee { get; set; }
    public bool EstVivant { get; set; }
}

// DTO pour une tuile avec informations complètes (incluant monstre s'il y en a un)
public class TuileAvecInfosDto
{
    public int X { get; set; }
    public int Y { get; set; }
    public string TypeTuile { get; set; }
    
    // Monstre présent sur la tuile (null si aucun)
    public InstanceMonstreDto Monstre { get; set; }
    
    // Indique si le joueur peut se déplacer sur cette tuile
    public bool EstAccessible { get; set; }
}

// DTO pour une grille 3x3 autour du joueur (comme demandé précédemment)
public class GrilleJeuDto
{
    public List<TuileAvecInfosDto> Tuiles { get; set; }
    
    // Position centrale de la grille (position du joueur)
    public int CentreX { get; set; }
    public int CentreY { get; set; }
}

// ============================================================================
// Exemple d'utilisation dans un contrôleur
// ============================================================================

    // Obtenir la grille 3x3 autour du joueur
    [HttpGet("grille/{joueurId}")]
    public async Task<ActionResult<GrilleJeuDto>> ObtenirGrille(int joueurId)
    {
        var joueur = await _combatService.ObtenirJoueur(joueurId);
        var tuiles = await _combatService.ObtenirTuilesAutourJoueur(joueurId);

        var grilleDto = new GrilleJeuDto
        {
            CentreX = joueur.X,
            CentreY = joueur.Y,
            Joueur = ConvertirJoueurVersDto(joueur),
            Tuiles = tuiles.Select(ConvertirTuileVersDto).ToList()
        };

        return Ok(grilleDto);
    }

    // Obtenir les détails d'un monstre spécifique
    [HttpGet("monstre/{x}/{y}")]
    public async Task<ActionResult<InstanceMonstreDto>> ObtenirMonstre(int x, int y)
    {
        var monstre = await _combatService.ObtenirMonstreSurTuile(x, y);
        
        if (monstre == null)
            return NotFound("Aucun monstre sur cette tuile");

        var monstreDto = ConvertirInstanceMonstreVersDto(monstre);
        return Ok(monstreDto);
    }

    // ============================================================================
    // Méthodes de conversion
    // ============================================================================

    private InstanceMonstreDto ConvertirInstanceMonstreVersDto(InstanceMonstre instanceMonstre)
    {
        return new InstanceMonstreDto
        {
            Id = instanceMonstre.Id,
            MonstreId = instanceMonstre.MonstreId,
            Nom = instanceMonstre.Monstre.Nom,
            SpriteUrl = instanceMonstre.Monstre.SpriteUrl,
            Niveau = instanceMonstre.Niveau,
            X = instanceMonstre.X,
            Y = instanceMonstre.Y,
            PointsVieActuels = instanceMonstre.PointsVieActuels,
            PointsVieMax = instanceMonstre.CalculerPointsVieMax(),
            Attaque = instanceMonstre.CalculerAttaque(),
            Defense = instanceMonstre.CalculerDefense(),
            Vitesse = instanceMonstre.CalculerVitesse(),
            ExperienceDonnee = instanceMonstre.Monstre.ExperienceBase * instanceMonstre.Niveau,
            EstVivant = instanceMonstre.PointsVieActuels > 0
        };
    }

    private TuileAvecInfosDto ConvertirTuileVersDto(Tuile tuile, Monstre monstre)
    {
        return new TuileAvecInfosDto
        {
            X = tuile.X,
            Y = tuile.Y,
            TypeTuile = tuile.TypeTuile,
            EstAccessible = tuile.EstAccessible,
            EstVille = tuile.EstVille,
            Monstre = monstre != null ? ConvertirInstanceMonstreVersDto(monstre) : null
        };
    }
}

namespace MyLittleRPG.Api.Models;

// Statistiques déjà ramenées à l'échelle du jeu par l'extracteur (MY_LITTLE_RPG), voir pokemons.json.
public class Pokemon
{
    public int ID { get; set; }
    public string Nom { get; set; } = "";
    public int HpBase { get; set; }
    public int ForceBase { get; set; }
    public int DefenseBase { get; set; }
    public int ExperienceBase { get; set; }
    public string URL { get; set; } = "";
    public string Type1 { get; set; } = "";
    public string? Type2 { get; set; }
}

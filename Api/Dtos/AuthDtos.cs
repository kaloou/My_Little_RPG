using System.ComponentModel.DataAnnotations;

namespace MyLittleRPG.Api.Dtos;

public record InscriptionDto(
    [EmailAddress(ErrorMessage = "Courriel invalide.")]
    [StringLength(45, ErrorMessage = "Courriel trop long (45 caractères maximum).")] string Email,
    [StringLength(128, MinimumLength = 6, ErrorMessage = "Le mot de passe doit avoir de 6 à 128 caractères.")] string MotDePasse,
    [Required(ErrorMessage = "Pseudo requis.")]
    [StringLength(45, ErrorMessage = "Pseudo trop long (45 caractères maximum).")] string Pseudo);

public record ConnexionDto(string Email, string MotDePasse);

// Le site n'a besoin que du jeton : il demande ensuite le personnage à /api/personnage/moi.
public record SessionDto(string Jeton);

using MyLittleRPG.Api.Models;

namespace MyLittleRPG.Api.Dtos;

public record InscriptionDto(string Email, string MotDePasse, string Pseudo);
public record ConnexionDto(string Email, string MotDePasse);

public record UtilisateurDto(int UtilisateurId, string Email, string Pseudo, DateTime DateInscription);

public record SessionDto(string Jeton, UtilisateurDto Utilisateur, PersonnageDto? Personnage)
{
    public static SessionDto De(string jeton, Utilisateur u) => new(
        jeton,
        new UtilisateurDto(u.UtilisateurId, u.Email, u.Pseudo, u.DateInscription),
        u.Personnage == null ? null : PersonnageDto.De(u.Personnage));
}

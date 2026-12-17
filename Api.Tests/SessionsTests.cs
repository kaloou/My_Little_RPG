using Microsoft.AspNetCore.Http;
using MyLittleRPG.Api.Services;
using Xunit;

namespace MyLittleRPG.Api.Tests;

public class SessionsTests
{
    static HttpRequest Requete(string autorisation)
    {
        var requete = new DefaultHttpContext().Request;
        requete.Headers.Authorization = autorisation;
        return requete;
    }

    [Fact]
    public void Jeton_IdentifieLeJoueurJusquaLaDeconnexion()
    {
        var requete = Requete($"Bearer {Sessions.Creer(42)}");
        Assert.Equal(42, Sessions.UtilisateurId(requete));
        Sessions.Supprimer(requete);
        Assert.Null(Sessions.UtilisateurId(requete));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Bearer ")]
    [InlineData("Bearer inconnu")]
    public void JetonInvalide_NIdentifiePersonne(string autorisation) =>
        Assert.Null(Sessions.UtilisateurId(Requete(autorisation)));
}

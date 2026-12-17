using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MyLittleRPG.Api.Controllers;
using MyLittleRPG.Api.Data;
using MyLittleRPG.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Toutes nos requêtes sont de petits JSON : on refuse les corps géants avant de les lire.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 10 * 1024);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
        // Toutes les erreurs de l'API sont du texte simple, que le site affiche tel quel.
        options.InvalidModelStateResponseFactory = contexte =>
        {
            var messages = contexte.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct().ToList();
            // Un message vide signale un JSON illisible ou incomplet.
            return new BadRequestObjectResult(messages.Contains("") ? "Requête invalide." : string.Join(" ", messages));
        })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.RespectRequiredConstructorParameters = true; // un champ absent donne un 400, pas un 0
        options.AllowInputFormatterExceptionMessages = false; // ne révèle pas nos noms de classes
    });
builder.Services.AddSwaggerGen();

// shortcut: seuls les sites servis en local sont acceptés, ajouter le domaine du site quand il sera hébergé.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .SetIsOriginAllowed(origine => Uri.TryCreate(origine, UriKind.Absolute, out var uri) && uri.IsLoopback)
    .WithMethods("GET", "POST", "PUT")
    .WithHeaders("Content-Type", "Authorization")));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (contexte, annulation) =>
        await contexte.HttpContext.Response.WriteAsync("Trop de tentatives, réessayez dans une minute.", annulation);
    options.AddPolicy(AuthController.LimiteTentatives, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress,
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Chaîne de connexion absente : copiez appsettings.Example.json vers appsettings.json.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    await Monde.Initialiser(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());

// L'exception complète va dans les journaux, jamais dans la réponse.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = e => e is BadHttpRequestException requete ? requete.StatusCode : StatusCodes.Status500InternalServerError,
    ExceptionHandler = http => http.Response.WriteAsync("La requête n'a pas pu être traitée, réessayez plus tard."),
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.MapControllers();

app.Run();

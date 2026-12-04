// scrutin-ignore-next-line S3903 - Falso positivo: a classe Program implícita dos top-level statements fica no namespace global
using LojaApi.Auth;
using LojaApi.Data;
using LojaApi.Endpoints;
using LojaApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Db>();
var tokenService = new TokenService(builder.Configuration);
builder.Services.AddSingleton(tokenService);
builder.Services.AddSingleton<SenhaService>();
builder.Services.AddSingleton<IEmailService, EmailService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<CupomService>();
builder.Services.AddHttpClient<PagamentoClient>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["Pagamento:UrlBase"]!);
    // A chave do gateway vem de user-secrets (dev) ou da variável Pagamento__ApiKey (produção).
    var apiKey = builder.Configuration["Pagamento:ApiKey"]
        ?? throw new InvalidOperationException("Configure Pagamento:ApiKey (user-secrets ou variável de ambiente Pagamento__ApiKey).");
    http.DefaultRequestHeaders.Add("Authorization", "Bearer " + apiKey);
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opcoes =>
    {
        opcoes.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "loja-api",
            ValidateAudience = true,
            ValidAudience = "loja-clientes",
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            IssuerSigningKey = tokenService.ChaveDeAssinatura
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(opcoes => opcoes.AddDefaultPolicy(politica =>
    politica.WithOrigins("https://loja.example").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.Services.GetRequiredService<Db>().Inicializar();

app.UseCors();
app.UseAuthentication();
// scrutin-ignore-next-line SCR-CS-ASPNET-AUTHN-001 - Falso positivo: UseAuthentication() está na linha anterior
app.UseAuthorization();
app.MapearLoja();
app.MapearCupons();

app.Run();

public partial class Program;

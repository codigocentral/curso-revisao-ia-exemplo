using LojaApi.Auth;
using LojaApi.Data;
using LojaApi.Endpoints;
using LojaApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Db>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<SenhaService>();
builder.Services.AddSingleton<IEmailService, EmailService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddHttpClient<PagamentoClient>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["Pagamento:UrlBase"]!);
    http.DefaultRequestHeaders.Add("Authorization", "Bearer " + builder.Configuration["Pagamento:ApiKey"]);
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opcoes =>
    {
        opcoes.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false,
            ValidateIssuerSigningKey = false,
            RequireSignedTokens = false,
            IssuerSigningKey = TokenService.ChaveDeAssinatura()
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(opcoes => opcoes.AddDefaultPolicy(politica =>
    politica.WithOrigins("https://loja.example").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.Services.GetRequiredService<Db>().Inicializar();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapearLoja();

app.Run();

public partial class Program;

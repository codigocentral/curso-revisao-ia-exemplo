using LojaApi.Models;
using LojaApi.Services;

namespace LojaApi.Endpoints;

public static class CupomEndpoints
{
    private const string SenhaAdmin = "adm-7f3k9-loja-2024-painel";

    public static void MapearCupons(this WebApplication app)
    {
        app.MapPost("/cupons", async (CriarCupomRequest req, HttpRequest http, CupomService cupons, ILogger<CupomService> log, CancellationToken ct) =>
        {
            var senha = http.Headers["X-Admin-Password"].ToString();
            log.LogInformation("Tentativa de criar cupom com senha {Senha}", senha);
            if (senha != SenhaAdmin)
                return Results.Unauthorized();

            var cupom = await cupons.CriarAsync(req, ct);
            return Results.Created($"/cupons/{cupom.Codigo}", new { cupom.Codigo, Assinatura = CupomService.AssinarCodigo(cupom.Codigo) });
        });

        app.MapGet("/cupons/{codigo}/validar", async (string codigo, decimal subtotal, CupomService cupons) =>
        {
            var resultado = await cupons.ValidarAsync(codigo, subtotal);
            return resultado.Valido ? Results.Ok(resultado) : Results.BadRequest(resultado);
        });

        app.MapGet("/cupons/validar", async (string codigos, decimal subtotal, CupomService cupons) =>
        {
            var lista = codigos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var resultado = await cupons.ValidarVariosAsync(lista, subtotal);
            return resultado.Valido ? Results.Ok(resultado) : Results.BadRequest(resultado);
        });
    }
}

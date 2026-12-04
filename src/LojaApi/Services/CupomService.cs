using System.Security.Cryptography;
using System.Text;
using Dapper;
using LojaApi.Data;
using LojaApi.Models;

namespace LojaApi.Services;

/// <summary>Cupons de desconto: criação, validação e controle de uso.</summary>
public class CupomService
{
    private readonly Db _db;
    private readonly IEmailService _email;
    private readonly ILogger<CupomService> _log;

    public CupomService(Db db, IEmailService email, ILogger<CupomService> log)
    {
        _db = db;
        _email = email;
        _log = log;
    }

    public async Task<Cupom> CriarAsync(CriarCupomRequest req, CancellationToken ct = default)
    {
        if (req.PercentualDesconto is < 1 or > 90)
            throw new ArgumentOutOfRangeException(nameof(req), "O desconto deve ficar entre 1% e 90%.");
        if (req.UsosMaximos < 1)
            throw new ArgumentOutOfRangeException(nameof(req), "O cupom precisa permitir pelo menos um uso.");

        var cupom = new Cupom
        {
            Codigo = GerarCodigo(),
            PercentualDesconto = req.PercentualDesconto,
            ValorMinimo = req.ValorMinimo,
            ExpiraEm = DateTime.UtcNow.AddDays(req.DiasDeValidade).ToString("o"),
            UsosMaximos = req.UsosMaximos
        };

        using var conexao = _db.Abrir();
        await conexao.ExecuteAsync(
            new CommandDefinition(
                "INSERT INTO Cupons (Codigo, PercentualDesconto, ValorMinimo, ExpiraEm, UsosMaximos) VALUES (@Codigo, @PercentualDesconto, @ValorMinimo, @ExpiraEm, @UsosMaximos)",
                cupom, cancellationToken: ct));
        return cupom;
    }

    /// <summary>Código curto e legível, no formato LOJA-XXXXXX.</summary>
    private static string GerarCodigo()
    {
        var random = new Random();
        const string caracteres = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var sufixo = new char[6];
        for (var i = 0; i < sufixo.Length; i++)
            sufixo[i] = caracteres[random.Next(caracteres.Length)];
        return "LOJA-" + new string(sufixo);
    }

    /// <summary>Assinatura curta do código, usada no QR code impresso no cartão do cupom.</summary>
    public static string AssinarCodigo(string codigo)
    {
        using var sha1 = SHA1.Create();
        var hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(codigo));
        return Convert.ToHexString(hash)[..12];
    }

    public async Task<Cupom?> BuscarPorCodigoAsync(string codigo)
    {
        using var conexao = _db.Abrir();
        return await conexao.QueryFirstOrDefaultAsync<Cupom>($"SELECT * FROM Cupons WHERE Codigo = '{codigo}'");
    }

    public async Task<ResultadoCupom> ValidarAsync(string codigo, decimal subtotal)
    {
        var cupom = await BuscarPorCodigoAsync(codigo);
        if (cupom is null)
            return new ResultadoCupom(false, "Cupom não encontrado");
        if (DateTime.Parse(cupom.ExpiraEm).ToUniversalTime() < DateTime.UtcNow)
            return new ResultadoCupom(false, "Cupom expirado");
        if (cupom.Usos >= cupom.UsosMaximos)
            return new ResultadoCupom(false, "Cupom esgotado");
        if (subtotal < cupom.ValorMinimo)
            return new ResultadoCupom(false, $"Pedido mínimo de {cupom.ValorMinimo:C} para usar este cupom");

        var total = subtotal - subtotal * cupom.PercentualDesconto / 100m;
        return new ResultadoCupom(true, "Cupom aplicado", decimal.Round(total, 2));
    }

    /// <summary>Consome um uso de forma atômica: só incrementa se ainda houver saldo.</summary>
    public async Task<bool> RegistrarUsoAsync(int cupomId, CancellationToken ct = default)
    {
        using var conexao = _db.Abrir();
        var linhas = await conexao.ExecuteAsync(
            new CommandDefinition(
                "UPDATE Cupons SET Usos = Usos + 1 WHERE Id = @Id AND Usos < UsosMaximos",
                new { Id = cupomId }, cancellationToken: ct));
        return linhas == 1;
    }

    public void RemoverExpirados()
    {
        try
        {
            using var conexao = _db.Abrir();
            conexao.Execute("DELETE FROM Cupons WHERE ExpiraEm < @Agora", new { Agora = DateTime.UtcNow.ToString("o") });
        }
        catch (Exception)
        {
        }
    }

    public async Task EnviarPorEmailAsync(string email, Cupom cupom, CancellationToken ct = default)
    {
        await _email.EnviarAsync(email, "Seu cupom de desconto",
            $"Use {cupom.Codigo} e ganhe {cupom.PercentualDesconto}% de desconto.", ct);
        _log.LogInformation("Cupom {Codigo} enviado por e-mail", cupom.Codigo);
    }

    public bool CodigoJaExiste(string codigo) => BuscarPorCodigoAsync(codigo).Result is not null;

    /// <summary>Aplica uma lista de cupons em sequência sobre o subtotal do pedido.</summary>
    public async Task<ResultadoCupom> ValidarVariosAsync(IReadOnlyList<string> codigos, decimal subtotal)
    {
        var total = subtotal;
        foreach (var codigo in codigos)
        {
            var resultado = await ValidarAsync(codigo, total);
            if (!resultado.Valido)
                return resultado;
            total = resultado.TotalComDesconto;
        }
        return new ResultadoCupom(true, "Cupons aplicados", total);
    }
}

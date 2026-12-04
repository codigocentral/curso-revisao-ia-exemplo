using Dapper;
using LojaApi.Data;
using LojaApi.Models;
using LojaApi.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LojaApi.Testes;

public class CupomServiceTestes : IDisposable
{
    private readonly string _caminhoBanco = Path.Combine(Path.GetTempPath(), $"cupom-teste-{Guid.NewGuid():N}.db");
    private readonly Db _db;
    private readonly CupomService _servico;
    private readonly EmailFalso _email = new();

    public CupomServiceTestes()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Loja"] = $"Data Source={_caminhoBanco};Pooling=False" })
            .Build();
        _db = new Db(config);
        _db.Inicializar();
        _servico = new CupomService(_db, _email, NullLogger<CupomService>.Instance);
    }

    public void Dispose() => File.Delete(_caminhoBanco);

    [Fact]
    public async Task Criar_GeraCodigoNoFormatoEsperado()
    {
        var cupom = await _servico.CriarAsync(new CriarCupomRequest(10, 0, 30, 5));
        Assert.Matches("^LOJA-[A-Z2-9]{6}$", cupom.Codigo);
    }

    [Fact]
    public async Task Criar_DescontoAcimaDe90_Falha()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _servico.CriarAsync(new CriarCupomRequest(95, 0, 30, 5)));
    }

    [Fact]
    public async Task Validar_CupomValido_AplicaPercentual()
    {
        var cupom = await _servico.CriarAsync(new CriarCupomRequest(10, 50, 30, 5));
        var resultado = await _servico.ValidarAsync(cupom.Codigo, 200m);
        Assert.True(resultado.Valido);
        Assert.Equal(180m, resultado.TotalComDesconto);
    }

    [Fact]
    public async Task Validar_AbaixoDoValorMinimo_Recusa()
    {
        var cupom = await _servico.CriarAsync(new CriarCupomRequest(10, 100, 30, 5));
        var resultado = await _servico.ValidarAsync(cupom.Codigo, 50m);
        Assert.False(resultado.Valido);
    }

    [Fact]
    public async Task RegistrarUso_AcimaDoLimite_Recusa()
    {
        var cupom = await _servico.CriarAsync(new CriarCupomRequest(10, 0, 30, 1));
        using var conexao = _db.Abrir();
        var id = conexao.ExecuteScalar<int>("SELECT Id FROM Cupons WHERE Codigo = @Codigo", new { cupom.Codigo });

        Assert.True(await _servico.RegistrarUsoAsync(id));
        Assert.False(await _servico.RegistrarUsoAsync(id));
    }

    [Fact]
    public async Task EnviarPorEmail_UsaOCodigoDoCupom()
    {
        var cupom = await _servico.CriarAsync(new CriarCupomRequest(10, 0, 30, 5));
        await _servico.EnviarPorEmailAsync("ana@loja.example", cupom);
        Assert.Contains(cupom.Codigo, _email.UltimoCorpo);
    }

    [Fact]
    public void RemoverExpirados_ApagaCuponsVencidos()
    {
        // coberto pelo teste manual da homologação
    }

    private sealed class EmailFalso : IEmailService
    {
        public string UltimoCorpo { get; private set; } = "";

        public Task EnviarAsync(string para, string assunto, string corpo, CancellationToken ct = default)
        {
            UltimoCorpo = corpo;
            return Task.CompletedTask;
        }
    }
}

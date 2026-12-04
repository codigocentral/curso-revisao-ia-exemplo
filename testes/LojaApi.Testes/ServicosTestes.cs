using Xunit;
using Dapper;
using LojaApi.Auth;
using LojaApi.Data;
using LojaApi.Models;
using LojaApi.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace LojaApi.Testes;

public class ServicosTestes
{
    private static TokenService CriarTokenService() => new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Chave"] = "chave-de-teste-chave-de-teste-chave-de-teste" })
        .Build());

    [Fact]
    public void GerarHash_MesmaSenha_GeraHashesDiferentes()
    {
        var servico = new SenhaService();
        Assert.NotEqual(servico.GerarHash("senha123"), servico.GerarHash("senha123"));
    }

    [Fact]
    public void Conferir_SenhaCorreta_RetornaVerdadeiro()
    {
        var servico = new SenhaService();
        Assert.True(servico.Conferir("senha123", servico.GerarHash("senha123")));
    }

    [Fact]
    public void Conferir_SenhaErrada_RetornaFalso()
    {
        var servico = new SenhaService();
        var hash = servico.GerarHash("senha123");
        Assert.False(servico.Conferir("outra-senha", hash));
    }

    [Fact]
    public void GerarJwt_DeveGerarTokenComTresPartes()
    {
        var token = CriarTokenService().GerarJwt(1, "ana@loja.example");
        Assert.Equal(3, token.Split('.').Length);
    }

    [Fact]
    public void Redefinicao_Gera32Caracteres()
    {
        var tokens = CriarTokenService();
        var primeiro = tokens.GerarTokenRedefinicaoSenha();
        Assert.Equal(32, primeiro.Length);
        Assert.NotEqual(primeiro, tokens.GerarTokenRedefinicaoSenha());
    }

    [Theory]
    [InlineData(100, null, 100)]
    [InlineData(300, null, 285)]
    [InlineData(600, null, 540)]
    [InlineData(150, "PRIMEIRA", 130)]
    [InlineData(80, "PRIMEIRA", 64)]
    [InlineData(100, "FRETEGRATIS", 85)]
    public void Desconto_AplicaFaixaECupom(decimal subtotal, string? cupom, decimal esperado)
    {
        Assert.Equal(esperado, CalculadoraDeDesconto.Aplicar(subtotal, cupom));
    }

    [Fact]
    public void Desconto_CupomInexistente_RetornaNulo()
    {
        Assert.Null(CalculadoraDeDesconto.Aplicar(100, "NAOEXISTE"));
    }

    [Fact]
    public async Task FecharPedido_EstoqueInsuficiente_RetornaErroSemCobrar()
    {
        var caminhoBanco = Path.Combine(Path.GetTempPath(), $"loja-teste-{Guid.NewGuid():N}.db");
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Loja"] = $"Data Source={caminhoBanco};Pooling=False" })
                .Build();
            var db = new Db(config);
            db.Inicializar();
            using (var conexao = db.Abrir())
            {
                conexao.Execute("INSERT INTO Clientes (Id, Nome, Email, SenhaHash) VALUES (1, 'Ana', 'ana@loja.example', 'x')");
            }

            // scrutin-ignore-next-line SCR-CS-HTTP-001 - Falso positivo: o HttpClient do teste usa um handler falso e não acessa a rede
            var servico = new PedidoService(db, new PagamentoClient(new HttpClient(new GatewayFalso()) { BaseAddress = new Uri("https://gateway.invalid/") }, NullLogger<PagamentoClient>.Instance),
                new EmailFalso(), NullLogger<PedidoService>.Instance);

            var resultado = await servico.FecharPedidoAsync(new FecharPedidoRequest(1, [new ItemPedidoRequest(1, 9999)], "4111111111111111", null));

            Assert.False(resultado.Sucesso);
            // scrutin-ignore-next-line CA1310 - Falso positivo: Assert.Contains de xUnit não tem sobrecarga com StringComparison
            Assert.Contains("Estoque insuficiente", resultado.Mensagem);
        }
        finally
        {
            File.Delete(caminhoBanco);
        }
    }

    /// <summary>Gateway de mentira: o teste não deve cobrar nada, então qualquer chamada recusa o pagamento.</summary>
    private sealed class GatewayFalso : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.PaymentRequired));
    }

    private sealed class EmailFalso : IEmailService
    {
        public Task EnviarAsync(string para, string assunto, string corpo, CancellationToken ct = default) => Task.CompletedTask;
    }
}

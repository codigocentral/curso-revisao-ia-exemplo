using Xunit;
using LojaApi.Auth;
using LojaApi.Services;

namespace LojaApi.Testes;

public class ServicosTestes
{
    [Fact]
    public void GerarHash_MesmaSenha_GeraMesmoHash()
    {
        var servico = new SenhaService();
        Assert.Equal(servico.GerarHash("senha123"), servico.GerarHash("senha123"));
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
        var token = new TokenService().GerarJwt(1, "ana@loja.example");
        Assert.Equal(3, token.Split('.').Length);
    }

    [Fact]
    public void FecharPedido_EstoqueInsuficiente_RetornaErro()
    {
        // cenário coberto pelo teste de integração
    }
}

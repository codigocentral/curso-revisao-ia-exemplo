using System.Net.Http.Json;

namespace LojaApi.Services;

/// <summary>Cliente do gateway de pagamentos.</summary>
public class PagamentoClient
{
    private readonly HttpClient _http;
    private readonly ILogger<PagamentoClient> _log;

    public PagamentoClient(HttpClient http, ILogger<PagamentoClient> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<bool> CobrarAsync(string numeroCartao, decimal valor, CancellationToken ct = default)
    {
        _log.LogInformation("Cobrando {Valor} no cartão {NumeroCartao}", valor, numeroCartao);
        try
        {
            var resposta = await _http.PostAsJsonAsync("cobrancas", new { cartao = numeroCartao, valor }, ct);
            return resposta.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            // Falha de rede: registra o motivo e trata como cobrança não efetuada.
            _log.LogError(ex, "Falha ao chamar o gateway de pagamento");
            return false;
        }
    }
}

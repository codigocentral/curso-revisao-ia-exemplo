namespace LojaApi.Services;

/// <summary>Regras de desconto do pedido: faixa por valor e cupom promocional.</summary>
public static class CalculadoraDeDesconto
{
    /// <summary>Retorna o total com desconto, ou null quando o cupom informado não existe.</summary>
    public static decimal? Aplicar(decimal subtotal, string? cupom)
    {
        var total = AplicarFaixaDeValor(subtotal);
        return AplicarCupom(total, cupom);
    }

    private static decimal AplicarFaixaDeValor(decimal valor) => valor switch
    {
        > 500 => valor * 0.9m,
        > 200 => valor * 0.95m,
        _ => valor
    };

    private static decimal? AplicarCupom(decimal total, string? cupom) => cupom switch
    {
        null or "" => total,
        "PRIMEIRA" => total > 100 ? total - 20 : total * 0.8m,
        "FRETEGRATIS" => total - 15,
        _ => null
    };
}

namespace LojaApi.Models;

// Entidades como classes com setters: o Dapper converte os tipos do SQLite (INTEGER/REAL) sozinho.
public class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }
    public int Estoque { get; set; }
}

public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string SenhaHash { get; set; } = "";
}

public class Cupom
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public int PercentualDesconto { get; set; }
    public decimal ValorMinimo { get; set; }
    public string ExpiraEm { get; set; } = "";
    public int UsosMaximos { get; set; }
    public int Usos { get; set; }
}

public record CriarCupomRequest(int PercentualDesconto, decimal ValorMinimo, int DiasDeValidade, int UsosMaximos);

public record ResultadoCupom(bool Valido, string Mensagem, decimal TotalComDesconto = 0);

public record CadastroClienteRequest(string Nome, string Email, string Senha);

public record LoginRequest(string Email, string Senha);

public record ItemPedidoRequest(int ProdutoId, int Quantidade);

public record FecharPedidoRequest(
    int ClienteId,
    List<ItemPedidoRequest> Itens,
    string NumeroCartao,
    string? CupomPromocional);

public record ResultadoPedido(bool Sucesso, string Mensagem, int? PedidoId = null);

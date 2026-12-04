using Dapper;
using LojaApi.Data;
using LojaApi.Models;
using Microsoft.Data.Sqlite;

namespace LojaApi.Services;

public class PedidoService
{
    private readonly Db _db;
    private readonly PagamentoClient _pagamento;
    private readonly IEmailService _email;
    private readonly ILogger<PedidoService> _log;

    public PedidoService(Db db, PagamentoClient pagamento, IEmailService email, ILogger<PedidoService> log)
    {
        _db = db;
        _pagamento = pagamento;
        _email = email;
        _log = log;
    }

    public async Task<ResultadoPedido> FecharPedidoAsync(FecharPedidoRequest req, CancellationToken ct = default)
    {
        var erro = Validar(req);
        if (erro is not null)
            return erro;

        using var conexao = _db.Abrir();
        var (cliente, total, erroPreparo) = Preparar(conexao, req);
        if (erroPreparo is not null)
            return erroPreparo;

        _log.LogInformation("Fechando pedido do cliente {ClienteId} com {Itens} item(ns)",
            cliente!.Id, req.Itens.Count);

        if (!await _pagamento.CobrarAsync(req.NumeroCartao, total, ct))
            return new ResultadoPedido(false, "Pagamento recusado");

        return await ConcluirAsync(conexao, req, cliente, total, ct);
    }

    /// <summary>Confere cliente, estoque e cupom, e devolve o total a cobrar.</summary>
    private static (Cliente? Cliente, decimal Total, ResultadoPedido? Erro) Preparar(SqliteConnection conexao, FecharPedidoRequest req)
    {
        var cliente = conexao.QueryFirstOrDefault<Cliente>("SELECT * FROM Clientes WHERE Id = @Id", new { Id = req.ClienteId });
        if (cliente is null)
            return (null, 0, new ResultadoPedido(false, "Cliente não encontrado"));

        var (subtotal, erroItens) = CalcularSubtotal(conexao, req.Itens);
        if (erroItens is not null)
            return (null, 0, erroItens);

        var total = CalculadoraDeDesconto.Aplicar(subtotal, req.CupomPromocional);
        if (total is null)
            return (null, 0, new ResultadoPedido(false, "Cupom inválido"));

        return (cliente, total.Value, null);
    }

    private async Task<ResultadoPedido> ConcluirAsync(SqliteConnection conexao, FecharPedidoRequest req, Cliente cliente, decimal total, CancellationToken ct)
    {
        BaixarEstoque(conexao, req.Itens);
        var pedidoId = RegistrarPedido(conexao, req.ClienteId, total);
        await _email.EnviarAsync(cliente.Email, "Pedido confirmado", $"Seu pedido {pedidoId} foi confirmado. Total: {total:C}", ct);
        return new ResultadoPedido(true, "Pedido fechado", pedidoId);
    }

    private static ResultadoPedido? Validar(FecharPedidoRequest? req)
    {
        if (req?.Itens is null || req.Itens.Count == 0)
            return new ResultadoPedido(false, "Pedido sem itens");
        if (string.IsNullOrWhiteSpace(req.NumeroCartao))
            return new ResultadoPedido(false, "Cartão obrigatório");
        return null;
    }

    private static (decimal Subtotal, ResultadoPedido? Erro) CalcularSubtotal(SqliteConnection conexao, List<ItemPedidoRequest> itens)
    {
        decimal subtotal = 0;
        foreach (var item in itens)
        {
            var produto = conexao.QueryFirstOrDefault<Produto>("SELECT * FROM Produtos WHERE Id = @Id", new { Id = item.ProdutoId });
            if (produto is null)
                return (0, new ResultadoPedido(false, $"Produto {item.ProdutoId} não existe"));
            if (item.Quantidade <= 0)
                return (0, new ResultadoPedido(false, "Quantidade inválida"));
            if (produto.Estoque < item.Quantidade)
                return (0, new ResultadoPedido(false, $"Estoque insuficiente de {produto.Nome}"));
            subtotal += produto.Preco * item.Quantidade;
        }
        return (subtotal, null);
    }

    private static void BaixarEstoque(SqliteConnection conexao, List<ItemPedidoRequest> itens)
    {
        foreach (var item in itens)
        {
            conexao.Execute("UPDATE Produtos SET Estoque = Estoque - @Qtd WHERE Id = @Id",
                new { Qtd = item.Quantidade, Id = item.ProdutoId });
        }
    }

    private static int RegistrarPedido(SqliteConnection conexao, int clienteId, decimal total) =>
        conexao.ExecuteScalar<int>(
            "INSERT INTO Pedidos (ClienteId, Total, CriadoEm) VALUES (@ClienteId, @Total, @CriadoEm); SELECT last_insert_rowid();",
            new { ClienteId = clienteId, Total = total, CriadoEm = DateTime.UtcNow.ToString("o") });
}

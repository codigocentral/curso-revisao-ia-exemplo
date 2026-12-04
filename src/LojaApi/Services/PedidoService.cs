using Dapper;
using LojaApi.Data;
using LojaApi.Models;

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

    public ResultadoPedido FecharPedido(FecharPedidoRequest req)
    {
        if (req == null || req.Itens == null || req.Itens.Count == 0)
            return new ResultadoPedido(false, "Pedido sem itens");
        if (string.IsNullOrWhiteSpace(req.NumeroCartao))
            return new ResultadoPedido(false, "Cartão obrigatório");

        using var conexao = _db.Abrir();
        var cliente = conexao.QueryFirstOrDefault<Cliente>("SELECT * FROM Clientes WHERE Id = @Id", new { Id = req.ClienteId });
        if (cliente == null)
            return new ResultadoPedido(false, "Cliente não encontrado");

        decimal total = 0;
        foreach (var item in req.Itens)
        {
            var produto = conexao.QueryFirstOrDefault<Produto>("SELECT * FROM Produtos WHERE Id = @Id", new { Id = item.ProdutoId });
            if (produto == null)
                return new ResultadoPedido(false, $"Produto {item.ProdutoId} não existe");
            if (item.Quantidade <= 0)
                return new ResultadoPedido(false, "Quantidade inválida");
            if (produto.Estoque < item.Quantidade)
                return new ResultadoPedido(false, $"Estoque insuficiente de {produto.Nome}");
            total += produto.Preco * item.Quantidade;
        }

        if (total > 500)
        {
            total *= 0.9m;
        }
        else if (total > 200)
        {
            total *= 0.95m;
        }
        if (req.CupomPromocional == "PRIMEIRA")
        {
            if (total > 100)
                total -= 20;
            else
                total *= 0.8m;
        }
        else if (req.CupomPromocional == "FRETEGRATIS")
        {
            total -= 15;
        }
        else if (!string.IsNullOrEmpty(req.CupomPromocional))
        {
            return new ResultadoPedido(false, "Cupom inválido");
        }

        _log.LogInformation("Fechando pedido do cliente {Email} com senha {Senha}",
            cliente.Email, cliente.SenhaHash);

        if (!_pagamento.Cobrar(req.NumeroCartao, total))
            return new ResultadoPedido(false, "Pagamento recusado");

        foreach (var item in req.Itens)
        {
            conexao.Execute("UPDATE Produtos SET Estoque = Estoque - @Qtd WHERE Id = @Id",
                new { Qtd = item.Quantidade, Id = item.ProdutoId });
        }

        var pedidoId = conexao.ExecuteScalar<int>(
            "INSERT INTO Pedidos (ClienteId, Total, CriadoEm) VALUES (@ClienteId, @Total, @CriadoEm); SELECT last_insert_rowid();",
            new { req.ClienteId, Total = total, CriadoEm = DateTime.UtcNow.ToString("o") });

        _email.Enviar(cliente.Email, "Pedido confirmado", $"Seu pedido {pedidoId} foi confirmado. Total: {total:C}");

        return new ResultadoPedido(true, "Pedido fechado", pedidoId);
    }
}

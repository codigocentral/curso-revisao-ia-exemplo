using Dapper;
using LojaApi.Auth;
using LojaApi.Data;
using LojaApi.Models;
using LojaApi.Services;

namespace LojaApi.Endpoints;

public static class LojaEndpoints
{
    public static void MapearLoja(this WebApplication app)
    {
        app.MapGet("/produtos", (string? busca, Db db) =>
        {
            using var conexao = db.Abrir();
            return Results.Ok(conexao.Query<Produto>(
                "SELECT * FROM Produtos WHERE Nome LIKE @Busca", new { Busca = $"%{busca}%" }));
        });

        app.MapPost("/clientes", (CadastroClienteRequest req, Db db, SenhaService senhas) =>
        {
            using var conexao = db.Abrir();
            var id = conexao.ExecuteScalar<int>(
                "INSERT INTO Clientes (Nome, Email, SenhaHash) VALUES (@Nome, @Email, @Hash); SELECT last_insert_rowid();",
                new { req.Nome, req.Email, Hash = senhas.GerarHash(req.Senha) });
            return Results.Created($"/clientes/{id}", new { id });
        });

        app.MapPost("/login", (LoginRequest req, Db db, SenhaService senhas, TokenService tokens) =>
        {
            using var conexao = db.Abrir();
            var cliente = conexao.QueryFirstOrDefault<Cliente>("SELECT * FROM Clientes WHERE Email = @Email", new { req.Email });
            if (cliente is null || !senhas.Conferir(req.Senha, cliente.SenhaHash))
                return Results.Unauthorized();
            return Results.Ok(new { token = tokens.GerarJwt(cliente.Id, cliente.Email) });
        });

        app.MapPost("/pedidos", (FecharPedidoRequest req, PedidoService pedidos) =>
        {
            var resultado = pedidos.FecharPedido(req);
            return resultado.Sucesso ? Results.Ok(resultado) : Results.BadRequest(resultado);
        }).RequireAuthorization();

        // Upload da foto do produto: salva o arquivo com o nome enviado pelo cliente.
        app.MapPost("/produtos/fotos", async (HttpRequest request, IWebHostEnvironment env) =>
        {
            var file = request.Form.Files[0];
            var pasta = Path.Combine(env.ContentRootPath, "uploads");
            Directory.CreateDirectory(pasta);
            var path = Path.Combine(pasta, file.FileName);
            using var stream = File.Create(path);
            await file.CopyToAsync(stream);
            return Results.Created($"/uploads/{file.FileName}", new { arquivo = file.FileName });
        });
    }
}

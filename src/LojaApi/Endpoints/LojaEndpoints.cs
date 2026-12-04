using Dapper;
using LojaApi.Auth;
using LojaApi.Data;
using LojaApi.Models;
using LojaApi.Services;

namespace LojaApi.Endpoints;

public static class LojaEndpoints
{
    private static readonly HashSet<string> ExtensoesPermitidas = [".jpg", ".jpeg", ".png", ".webp"];

    public static void MapearLoja(this WebApplication app)
    {
        MapearProdutos(app);
        MapearClientes(app);
        MapearPedidos(app);
    }

    private static void MapearProdutos(WebApplication app)
    {
        app.MapGet("/produtos", (string? busca, Db db) =>
        {
            using var conexao = db.Abrir();
            return Results.Ok(conexao.Query<Produto>(
                "SELECT * FROM Produtos WHERE Nome LIKE @Busca", new { Busca = $"%{busca}%" }));
        });

        // Upload da foto do produto: o nome gravado em disco é gerado pelo servidor,
        // e só extensões de imagem conhecidas são aceitas.
        app.MapPost("/produtos/fotos", async (HttpRequest request, IWebHostEnvironment env) =>
        {
            var envio = request.Form.Files.FirstOrDefault();
            if (envio is null || envio.Length == 0 || envio.Length > 2_000_000)
                return Results.BadRequest("Envie uma imagem de até 2 MB.");

            var extensao = Path.GetExtension(Path.GetFileName(envio.FileName)).ToLowerInvariant();
            // scrutin-ignore-next-line CA1310 - Falso positivo: HashSet.Contains não tem sobrecarga com StringComparison
            if (!ExtensoesPermitidas.Contains(extensao))
                return Results.BadRequest("Extensão não permitida.");

            var pasta = Path.GetFullPath(Path.Combine(env.ContentRootPath, "uploads"));
            Directory.CreateDirectory(pasta);
            var destino = Path.GetFullPath(Path.Combine(pasta, Guid.NewGuid().ToString("N") + extensao));
            if (!destino.StartsWith(pasta + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                return Results.BadRequest("Caminho inválido.");

            await using var stream = File.Create(destino);
            await envio.CopyToAsync(stream);
            return Results.Created($"/uploads/{Path.GetFileName(destino)}", new { arquivo = Path.GetFileName(destino) });
        });
    }

    private static void MapearClientes(WebApplication app)
    {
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
    }

    private static void MapearPedidos(WebApplication app)
    {
        app.MapPost("/pedidos", async (FecharPedidoRequest req, PedidoService pedidos, CancellationToken ct) =>
        {
            var resultado = await pedidos.FecharPedidoAsync(req, ct);
            return resultado.Sucesso ? Results.Ok(resultado) : Results.BadRequest(resultado);
        }).RequireAuthorization();
    }
}

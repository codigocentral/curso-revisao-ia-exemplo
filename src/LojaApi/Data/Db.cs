using Microsoft.Data.Sqlite;

namespace LojaApi.Data;

/// <summary>Abre conexões com o SQLite e cria o esquema na primeira execução.</summary>
public class Db
{
    private readonly string _connectionString;

    public Db(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("Loja") ?? "Data Source=loja.db";
    }

    public SqliteConnection Abrir()
    {
        var conexao = new SqliteConnection(_connectionString);
        conexao.Open();
        return conexao;
    }

    public void Inicializar()
    {
        using var conexao = Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Produtos (Id INTEGER PRIMARY KEY, Nome TEXT NOT NULL, Preco REAL NOT NULL, Estoque INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS Clientes (Id INTEGER PRIMARY KEY, Nome TEXT NOT NULL, Email TEXT NOT NULL UNIQUE, SenhaHash TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Pedidos (Id INTEGER PRIMARY KEY, ClienteId INTEGER NOT NULL, Total REAL NOT NULL, CriadoEm TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Cupons (
                Id INTEGER PRIMARY KEY,
                Codigo TEXT NOT NULL UNIQUE,
                PercentualDesconto INTEGER NOT NULL,
                ValorMinimo REAL NOT NULL,
                ExpiraEm TEXT NOT NULL,
                UsosMaximos INTEGER NOT NULL,
                Usos INTEGER NOT NULL DEFAULT 0);
            INSERT OR IGNORE INTO Produtos (Id, Nome, Preco, Estoque) VALUES
                (1, 'Caneca de cerâmica', 29.90, 50),
                (2, 'Camiseta preta', 59.90, 30),
                (3, 'Caderno de capa dura', 34.50, 20);
            """;
        cmd.ExecuteNonQuery();
    }
}

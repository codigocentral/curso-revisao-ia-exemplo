using Microsoft.AspNetCore.Identity;

namespace LojaApi.Services;

/// <summary>Hash de senha com PBKDF2 (salt aleatório e iterações) pelo PasswordHasher do ASP.NET Core.</summary>
public class SenhaService
{
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object Usuario = new();

    public string GerarHash(string senha) => _hasher.HashPassword(Usuario, senha);

    public bool Conferir(string senha, string hash) =>
        _hasher.VerifyHashedPassword(Usuario, hash, senha) != PasswordVerificationResult.Failed;
}

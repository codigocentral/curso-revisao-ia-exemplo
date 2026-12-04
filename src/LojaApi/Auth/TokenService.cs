using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace LojaApi.Auth;

public class TokenService
{
    private readonly SymmetricSecurityKey _chave;

    /// <summary>
    /// A chave de assinatura vem da configuração (user-secrets em desenvolvimento,
    /// variável de ambiente Jwt__Chave em produção). Nunca fica no código.
    /// </summary>
    public TokenService(IConfiguration config)
    {
        var chave = config["Jwt:Chave"];
        if (string.IsNullOrWhiteSpace(chave) || chave.Length < 32)
            throw new InvalidOperationException(
                "Configure Jwt:Chave com pelo menos 32 caracteres (user-secrets ou variável de ambiente Jwt__Chave).");
        _chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave));
    }

    public SymmetricSecurityKey ChaveDeAssinatura => _chave;

    public string GerarJwt(int clienteId, string email)
    {
        var credenciais = new SigningCredentials(_chave, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, clienteId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email)
        };
        var token = new JwtSecurityToken("loja-api", "loja-clientes", claims,
            expires: DateTime.UtcNow.AddHours(8), signingCredentials: credenciais);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Token de redefinição de senha enviado por e-mail.</summary>
    public string GerarTokenRedefinicaoSenha()
    {
        var random = new Random();
        var caracteres = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var token = new char[32];
        for (var i = 0; i < token.Length; i++)
            token[i] = caracteres[random.Next(caracteres.Length)];
        return new string(token);
    }
}

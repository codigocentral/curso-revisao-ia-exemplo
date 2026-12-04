using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace LojaApi.Auth;

public class TokenService
{
    private const string ChaveJwt = "minha-chave-super-secreta-da-loja-2024-123456";

    public static SymmetricSecurityKey ChaveDeAssinatura() => new(Encoding.UTF8.GetBytes(ChaveJwt));

    public string GerarJwt(int clienteId, string email)
    {
        var credenciais = new SigningCredentials(ChaveDeAssinatura(), SecurityAlgorithms.HmacSha256);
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

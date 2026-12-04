using System.Security.Cryptography;
using System.Text;

namespace LojaApi.Services;

public class SenhaService
{
    public string GerarHash(string senha)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(senha));
        return Convert.ToHexString(bytes);
    }

    public bool Conferir(string senha, string hash) => GerarHash(senha) == hash;
}

using System.Security.Cryptography;
using System.Text;

namespace HealthMap.Domain.Services;

/// <summary>
/// Geração de tokens aleatórios e derivação de hash para armazenamento.
/// Os tokens em texto claro são devolvidos apenas ao usuário (por e-mail);
/// o banco guarda somente o hash SHA-256.
/// </summary>
public static class TokenSeguranca
{
    private const int TokenBytes = 32;

    public static string GerarToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenBytes);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static string Hash(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hash);
    }
}

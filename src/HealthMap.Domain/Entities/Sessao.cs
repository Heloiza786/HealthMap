namespace HealthMap.Domain.Entities;

/// <summary>
/// Sessão de autenticação do usuário. Apenas o hash do token é armazenado
/// (SHA-256), de forma que o vazamento do banco não permita reutilizar sessões.
/// </summary>
public class Sessao
{
    public string IdSessao { get; set; } = Guid.NewGuid().ToString();
    public string IdUsuario { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CriadaEm { get; set; } = DateTime.UtcNow;
    public DateTime ExpiraEm { get; set; } = DateTime.UtcNow;
    public DateTime? RevogadaEm { get; set; }
}

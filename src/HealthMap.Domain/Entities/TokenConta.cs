namespace HealthMap.Domain.Entities;

/// <summary>
/// Token de uso único para fluxos de conta (confirmação de e-mail e
/// redefinição de senha). O token em texto claro nunca é persistido;
/// apenas o hash SHA-256 é gravado no banco.
/// </summary>
public class TokenConta
{
    public string IdToken { get; set; } = Guid.NewGuid().ToString();
    public string IdUsuario { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty; // "confirmacao_email" | "reset_senha"
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public DateTime ExpiraEm { get; set; } = DateTime.UtcNow;
    public DateTime? UsadoEm { get; set; }
}

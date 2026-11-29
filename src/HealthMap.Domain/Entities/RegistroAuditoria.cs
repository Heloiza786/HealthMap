namespace HealthMap.Domain.Entities;

/// <summary>
/// Registro de auditoria de tentativas de acesso relevantes (permitidas e
/// negadas), exigido pelo controle de acesso por médico (Aula 11) e pela
/// revisão de logs da LGPD (Aula 12). Nunca armazena o token de acesso.
/// </summary>
public class RegistroAuditoria
{
    public string IdAuditoria { get; set; } = Guid.NewGuid().ToString();
    public string? IdUsuario { get; set; }
    public string? TipoUsuario { get; set; }
    public string Acao { get; set; } = string.Empty;
    public string Recurso { get; set; } = string.Empty;
    public string? IdRecurso { get; set; }
    public string Resultado { get; set; } = "negado"; // "permitido" | "negado"
    public string Motivo { get; set; } = string.Empty;
    public string? IpOrigem { get; set; }
    public DateTime DataHora { get; set; } = DateTime.UtcNow;
}

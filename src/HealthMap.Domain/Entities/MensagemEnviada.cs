namespace HealthMap.Domain.Entities;

/// <summary>
/// Log das mensagens de e-mail enviadas pelo backend (confirmação de e-mail,
/// redefinição de senha). Mantém apenas o destinatário e o tipo da mensagem,
/// sem conteúdo sensível, para fins de auditoria e suporte.
/// </summary>
public class MensagemEnviada
{
    public string IdMensagem { get; set; } = Guid.NewGuid().ToString();
    public string Destinatario { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty; // "confirmacao_email" | "reset_senha" | "outro"
    public string Assunto { get; set; } = string.Empty;
    public string Status { get; set; } = "pendente"; // "pendente" | "enviado" | "erro"
    public string? Erro { get; set; }
    public DateTime CriadaEm { get; set; } = DateTime.UtcNow;
    public DateTime? EnviadaEm { get; set; }
}

namespace HealthMap.Domain.Interfaces;

/// <summary>
/// Abstração para envio de e-mails transacionais (confirmação de e-mail e
/// redefinição de senha). A implementação padrão registra a mensagem em
/// banco e escreve no log; em produção pode ser substituída por SMTP/API.
/// </summary>
public interface IEmailSender
{
    Task<ResultadoEnvio> EnviarAsync(string destinatario, string assunto, string corpoTexto, string corpoHtml);
}

public record ResultadoEnvio(bool Sucesso, string? Erro = null);

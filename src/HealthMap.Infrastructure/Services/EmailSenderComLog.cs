using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace HealthMap.Infrastructure.Services;

/// <summary>
/// Enviador de e-mails transacionais usado em desenvolvimento/demonstração.
/// Registra a mensagem na tabela de log (LGPD — rastreabilidade) e escreve
/// no console. Em produção, trocar por um provedor real (SMTP/API) sem
/// alterar a interface <see cref="IEmailSender"/>.
/// </summary>
public class EmailSenderComLog : IEmailSender
{
    private readonly IMensagemEnviadaRepository _mensagens;
    private readonly ILogger<EmailSenderComLog> _logger;

    public EmailSenderComLog(IMensagemEnviadaRepository mensagens, ILogger<EmailSenderComLog> logger)
    {
        _mensagens = mensagens;
        _logger = logger;
    }

    public async Task<ResultadoEnvio> EnviarAsync(string destinatario, string assunto, string corpoTexto, string corpoHtml)
    {
        var mensagem = new MensagemEnviada
        {
            Destinatario = destinatario,
            Assunto = assunto,
            Tipo = assunto.Contains("Confirme", StringComparison.OrdinalIgnoreCase) ? "confirmacao_email"
                : assunto.Contains("Redefinição", StringComparison.OrdinalIgnoreCase) ? "reset_senha"
                : "outro",
            Status = "enviado",
            EnviadaEm = DateTime.UtcNow,
        };

        try
        {
            // Neste ambiente acadêmico não há servidor SMTP configurado:
            // o "envio" é registrado e exibido no log da aplicação.
            _mensagens.Add(mensagem);
            _logger.LogInformation(
                "[EMAIL] Para: {Destinatario} | Assunto: {Assunto} | Corpo: {Corpo}",
                destinatario, assunto, corpoTexto);

            await Task.CompletedTask;
            return new ResultadoEnvio(true);
        }
        catch (Exception ex)
        {
            mensagem.Status = "erro";
            mensagem.Erro = ex.Message;
            _logger.LogError(ex, "[EMAIL] Falha ao registrar envio para {Destinatario}", destinatario);
            return new ResultadoEnvio(false, ex.Message);
        }
    }
}

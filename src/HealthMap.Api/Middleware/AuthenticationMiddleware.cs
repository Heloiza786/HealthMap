using HealthMap.Domain.Entities;
using HealthMap.Domain.Services;

namespace HealthMap.Api.Middleware;

/// <summary>
/// Lê o header <c>Authorization: Bearer &lt;token&gt;</c> e valida a sessão
/// no backend antes de qualquer endpoint. O usuário autenticado fica
/// disponível via <see cref="HttpContextExtensions.GetUsuarioAutenticado"/>.
/// Tokens inválidos/expirados geram registro de auditoria.
/// </summary>
public class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthenticationMiddleware> _logger;

    public AuthenticationMiddleware(RequestDelegate next, ILogger<AuthenticationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authorization) &&
            authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authorization["Bearer ".Length..].Trim();
            var sessoes = context.RequestServices.GetRequiredService<SessaoService>();

            var usuario = sessoes.Validar(token);
            if (usuario is not null)
            {
                context.SetUsuarioAutenticado(usuario);
            }
            else
            {
                context.Items[HttpContextExtensions.ItemFalhaAutenticacao] = true;

                var auditoria = context.RequestServices.GetRequiredService<AuditoriaService>();
                auditoria.RegistrarNegado(
                    usuario: null,
                    tipoUsuario: null,
                    acao: "autenticacao",
                    recurso: context.Request.Path,
                    idRecurso: null,
                    motivo: "Token de sessão inválido, expirado ou revogado",
                    ipOrigem: context.Connection.RemoteIpAddress?.ToString());

                _logger.LogWarning("Token de sessão inválido para {Path}", context.Request.Path);
            }
        }

        await _next(context);
    }
}

public static class HttpContextExtensions
{
    public const string ItemUsuarioAutenticado = "UsuarioAutenticado";
    public const string ItemFalhaAutenticacao = "FalhaAutenticacao";

    public static void SetUsuarioAutenticado(this HttpContext context, Usuario usuario) =>
        context.Items[ItemUsuarioAutenticado] = usuario;

    public static Usuario? GetUsuarioAutenticado(this HttpContext context) =>
        context.Items.TryGetValue(ItemUsuarioAutenticado, out var value) ? value as Usuario : null;

    /// <summary>
    /// Exige usuário autenticado. Em caso de falha devolve a resposta 401
    /// que deve ser retornada imediatamente pelo endpoint.
    /// </summary>
    public static (Usuario? Usuario, IResult? Erro) ExigirAutenticado(this HttpContext context)
    {
        var usuario = context.GetUsuarioAutenticado();
        if (usuario is not null)
            return (usuario, null);

        var falha = context.Items.TryGetValue(ItemFalhaAutenticacao, out var _);
        var mensagem = falha
            ? "Sessão inválida ou expirada. Faça login novamente."
            : "Não autenticado. Faça login para continuar.";

        return (null, Results.Json(new { error = mensagem }, statusCode: StatusCodes.Status401Unauthorized));
    }
}

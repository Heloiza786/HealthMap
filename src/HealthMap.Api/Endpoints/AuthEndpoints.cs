using HealthMap.Domain.Interfaces;
using HealthMap.Domain.Services;
using HealthMap.Api.Dtos;
using HealthMap.Api.Middleware;

namespace HealthMap.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");
        group.AddEndpointFilter<ValidationEndpointFilter>();

        // ── Login (sessão real, validada no backend) ──
        group.MapPost("/login", (LoginRequest req, AuthService auth, SessaoService sessoes,
            ControleAcessoService acesso, AuditoriaService auditoria, HttpContext http) =>
        {
            var ip = http.Connection.RemoteIpAddress?.ToString();
            var usuario = auth.Autenticar(req.Email, req.Senha);
            if (usuario is null)
            {
                auditoria.RegistrarNegado(null, null, "login", "auth", null, "Credenciais inválidas", ip);
                return Results.Json(new { error = "E-mail ou senha inválidos." }, statusCode: StatusCodes.Status401Unauthorized);
            }

            var tipo = acesso.TipoDoUsuario(usuario);
            if (!usuario.EmailConfirmado)
            {
                auditoria.RegistrarNegado(usuario, tipo, "login", "auth", usuario.IdUsuario,
                    "E-mail ainda não confirmado", ip);
                return Results.Json(new
                {
                    error = "Confirme seu e-mail antes de entrar. Enviamos um link de confirmação para o seu e-mail.",
                    code = "EMAIL_NAO_CONFIRMADO",
                }, statusCode: StatusCodes.Status403Forbidden);
            }

            var (sucesso, token, _, erro) = sessoes.CriarSessao(usuario.IdUsuario);
            if (!sucesso)
                return Results.Json(new { error = erro }, statusCode: StatusCodes.Status401Unauthorized);

            auditoria.RegistrarPermitido(usuario, tipo, "login", "auth", usuario.IdUsuario, "Login realizado com sucesso", ip);
            return Results.Ok(new LoginResponse(token!, usuario.IdUsuario, usuario.Nome, usuario.Email, tipo, usuario.EmailConfirmado));
        });

        // ── Logout (revoga a sessão atual) ──
        group.MapPost("/logout", (HttpContext http, SessaoService sessoes) =>
        {
            var authorization = http.Request.Headers.Authorization.ToString();
            if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                sessoes.Revogar(authorization["Bearer ".Length..].Trim());

            return Results.NoContent();
        });

        // ── Cadastros (Aula 13: confirmação de senha + token de confirmação de e-mail) ──
        group.MapPost("/register-paciente", async (RegisterPacienteRequest req, ContaService contas, IConfiguration config) =>
        {
            var resultado = await contas.RegistrarPacienteAsync(new DadosRegistroPaciente(
                req.Nome, req.Email, req.Senha, req.ConfirmarSenha, req.Cpf,
                req.Telefone ?? string.Empty, req.DataNascimento, req.PlanoSaude ?? string.Empty,
                req.Endereco ?? string.Empty, req.ConsentimentoLgpd));

            if (!resultado.Sucesso)
                return Results.BadRequest(new { error = resultado.Erro });

            return Results.Created($"/api/pacientes/{resultado.Usuario!.IdUsuario}", new
            {
                usuarioId = resultado.Usuario.IdUsuario,
                emailConfirmado = false,
                message = "Cadastro realizado! Enviamos um link de confirmação para o seu e-mail.",
                _devToken = DevToken(config, resultado.TokenConfirmacao),
            });
        });

        group.MapPost("/register-medico", async (RegisterMedicoRequest req, ContaService contas, IConfiguration config) =>
        {
            var resultado = await contas.RegistrarMedicoAsync(new DadosRegistroMedico(
                req.Nome, req.Email, req.Senha, req.ConfirmarSenha, req.Cpf,
                req.Telefone ?? string.Empty, req.DataNascimento, req.Crm, req.Especialidade,
                req.ConsentimentoLgpd));

            if (!resultado.Sucesso)
                return Results.BadRequest(new { error = resultado.Erro });

            return Results.Created($"/api/medicos/{resultado.Usuario!.IdUsuario}", new
            {
                usuarioId = resultado.Usuario.IdUsuario,
                emailConfirmado = false,
                message = "Cadastro realizado! Enviamos um link de confirmação para o seu e-mail.",
                _devToken = DevToken(config, resultado.TokenConfirmacao),
            });
        });

        group.MapPost("/register-secretaria", async (RegisterSecretariaRequest req, ContaService contas, IConfiguration config) =>
        {
            var resultado = await contas.RegistrarSecretariaAsync(new DadosRegistroSecretaria(
                req.Nome, req.Email, req.Senha, req.ConfirmarSenha, req.Cpf,
                req.Telefone ?? string.Empty, req.DataNascimento, req.TurnoTrabalho ?? string.Empty,
                req.ConsentimentoLgpd));

            if (!resultado.Sucesso)
                return Results.BadRequest(new { error = resultado.Erro });

            return Results.Created($"/api/secretarias/{resultado.Usuario!.IdUsuario}", new
            {
                usuarioId = resultado.Usuario.IdUsuario,
                emailConfirmado = false,
                message = "Cadastro realizado! Enviamos um link de confirmação para o seu e-mail.",
                _devToken = DevToken(config, resultado.TokenConfirmacao),
            });
        });

        // ── Confirmação de e-mail (Aula 13) ──
        group.MapPost("/confirmar-email", (ConfirmarEmailRequest req, ContaService contas) =>
        {
            var resultado = contas.ConfirmarEmail(req.Token);
            return resultado.Sucesso
                ? Results.Ok(new { success = true, message = resultado.Mensagem })
                : Results.BadRequest(new { success = false, error = resultado.Erro });
        });

        group.MapPost("/reenviar-confirmacao", async (ReenviarConfirmacaoRequest req, ContaService contas, IConfiguration config) =>
        {
            var resultado = await contas.ReenviarConfirmacaoAsync(req.Email);
            var resposta = new
            {
                success = true,
                message = resultado.Enviado
                    ? "Enviamos um novo link de confirmação. Verifique seu e-mail."
                    : "Se o e-mail existir no sistema e ainda não tiver sido confirmado, você receberá um novo link de confirmação.",
                _devToken = DevToken(config, resultado.Token),
            };
            return Results.Ok(resposta);
        });

        // ── Redefinição de senha (Aula 14) ──
        group.MapPost("/esqueci-senha", async (EsqueciSenhaRequest req, ContaService contas, IConfiguration config) =>
        {
            var resultado = await contas.SolicitarResetSenhaAsync(req.Email);
            return Results.Ok(new
            {
                success = true,
                message = "Se o e-mail existir no sistema, você receberá um link para redefinir sua senha.",
                _devToken = DevToken(config, resultado.Token),
            });
        });

        group.MapGet("/validar-token-reset", (string token, ContaService contas) =>
        {
            var (sucesso, erro, emailMascarado) = contas.ValidarTokenReset(token);
            return sucesso
                ? Results.Ok(new { success = true, emailMascarado })
                : Results.BadRequest(new { success = false, error = erro });
        });

        group.MapPost("/redefinir-senha", (RedefinirSenhaRequest req, ContaService contas, AuditoriaService auditoria, HttpContext http) =>
        {
            var resultado = contas.RedefinirSenha(req.Token, req.NovaSenha, req.ConfirmarSenha);
            if (!resultado.Sucesso)
                return Results.BadRequest(new { success = false, error = resultado.Erro });

            auditoria.Registrar(null, null, "redefinir_senha", "auth", null,
                permitido: true, motivo: "Senha redefinida via token de e-mail",
                ipOrigem: http.Connection.RemoteIpAddress?.ToString());

            return Results.Ok(new { success = true, message = resultado.Mensagem });
        });
    }

    /// <summary>
    /// O token de desenvolvimento só é exposto quando <c>Email:DevMode=true</c>,
    /// permitindo validar os fluxos localmente sem servidor de e-mail real.
    /// </summary>
    private static string? DevToken(IConfiguration config, string? token) =>
        config.GetValue<bool>("Email:DevMode") ? token : null;
}

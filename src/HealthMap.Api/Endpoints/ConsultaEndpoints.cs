using HealthMap.Domain.Interfaces;
using HealthMap.Domain.Services;
using HealthMap.Api.Dtos;
using HealthMap.Api.Middleware;

namespace HealthMap.Api.Endpoints;

public static class ConsultaEndpoints
{
    public static void MapConsultaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/consultas");
        group.AddEndpointFilter<ValidationEndpointFilter>();

        // Listagem filtrada por perfil: médico vê apenas as próprias consultas;
        // paciente apenas as suas; admin/secretária veem todas.
        group.MapGet("/", (IConsultaRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            var consultas = acesso.FiltrarConsultas(usuario!, repo.GetAll());
            auditoria.RegistrarPermitido(usuario, tipo, "listar_consultas", "consultas", null,
                "Listagem filtrada conforme o perfil", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(consultas);
        });

        group.MapGet("/{id}", (string id, IConsultaRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var c = repo.GetById(id);
            if (c is null)
                return Results.NotFound(new { error = "Consulta não encontrada." });

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.PodeVerConsulta(usuario!, c))
            {
                auditoria.RegistrarNegado(usuario, tipo, "ver_consulta", "consultas", id,
                    "Usuário sem vínculo com esta consulta", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: você não tem permissão para visualizar esta consulta." }, statusCode: StatusCodes.Status403Forbidden);
            }

            auditoria.RegistrarPermitido(usuario, tipo, "ver_consulta", "consultas", id,
                "Consulta acessada pelo responsável", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(c);
        });

        group.MapPost("/agendar", (AgendarConsultaRequest req, ConsultaService service, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.PodeAgendarParaPaciente(usuario!, req.IdPaciente))
            {
                auditoria.RegistrarNegado(usuario, tipo, "agendar_consulta", "consultas", null,
                    "Paciente tentou agendar consulta para outra pessoa", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: você só pode agendar consultas para si mesmo." }, statusCode: StatusCodes.Status403Forbidden);
            }

            var (consulta, _) = service.Agendar(
                req.IdPaciente, req.IdMedico, req.DataHora,
                req.QueixaPrincipal ?? string.Empty, usuario!.IdUsuario);

            auditoria.RegistrarPermitido(usuario, tipo, "agendar_consulta", "consultas", consulta.IdConsulta,
                "Consulta agendada", http.Connection.RemoteIpAddress?.ToString());
            return Results.Created($"/api/consultas/{consulta.IdConsulta}", consulta);
        });

        group.MapPost("/{id}/cancelar", (string id, ConsultaService service, IConsultaRepository repo, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var c = repo.GetById(id);
            if (c is null) throw new DomainException("Consulta não encontrada.");

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.PodeAlterarConsulta(usuario!, c))
            {
                auditoria.RegistrarNegado(usuario, tipo, "cancelar_consulta", "consultas", id,
                    "Usuário sem permissão para cancelar esta consulta", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: somente o médico responsável ou o administrador podem cancelar esta consulta." }, statusCode: StatusCodes.Status403Forbidden);
            }

            service.Cancelar(id);
            auditoria.RegistrarPermitido(usuario, tipo, "cancelar_consulta", "consultas", id,
                "Consulta cancelada", http.Connection.RemoteIpAddress?.ToString());
            return Results.NoContent();
        });

        group.MapPost("/{id}/concluir", (string id, ConsultaService service, IConsultaRepository repo, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var c = repo.GetById(id);
            if (c is null) throw new DomainException("Consulta não encontrada.");

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.PodeAlterarConsulta(usuario!, c))
            {
                auditoria.RegistrarNegado(usuario, tipo, "concluir_consulta", "consultas", id,
                    "Usuário sem permissão para concluir esta consulta", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: somente o médico responsável ou o administrador podem concluir esta consulta." }, statusCode: StatusCodes.Status403Forbidden);
            }

            service.Concluir(id);
            auditoria.RegistrarPermitido(usuario, tipo, "concluir_consulta", "consultas", id,
                "Consulta concluída", http.Connection.RemoteIpAddress?.ToString());
            return Results.NoContent();
        });

        group.MapPost("/{id}/reagendar", (string id, ReagendarConsultaRequest req, ConsultaService service,
            IConsultaRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var c = repo.GetById(id);
            if (c is null) throw new DomainException("Consulta não encontrada.");

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.PodeAlterarConsulta(usuario!, c))
            {
                auditoria.RegistrarNegado(usuario, tipo, "reagendar_consulta", "consultas", id,
                    "Usuário sem permissão para reagendar esta consulta", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: somente o médico responsável ou o administrador podem reagendar esta consulta." }, statusCode: StatusCodes.Status403Forbidden);
            }

            service.Reagendar(id, req.DataHora);
            auditoria.RegistrarPermitido(usuario, tipo, "reagendar_consulta", "consultas", id,
                "Consulta reagendada", http.Connection.RemoteIpAddress?.ToString());
            return Results.NoContent();
        });
    }

    public static void MapFeedbackEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/feedback");
        group.AddEndpointFilter<ValidationEndpointFilter>();

        group.MapPost("/", (FeedbackRequest req, FeedbackService service, IConsultaRepository consultas,
            HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var consulta = consultas.GetById(req.IdConsulta)
                ?? throw new DomainException("Consulta não encontrada.");

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (tipo != TiposUsuario.Admin && consulta.IdPaciente != usuario!.IdUsuario)
            {
                auditoria.RegistrarNegado(usuario, tipo, "registrar_feedback", "consultas", req.IdConsulta,
                    "Feedback em consulta de outro paciente", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: você só pode avaliar as suas próprias consultas." }, statusCode: StatusCodes.Status403Forbidden);
            }

            var feedback = service.Registrar(req.IdConsulta, req.NotaAtendimento, req.Comentario ?? string.Empty);
            auditoria.RegistrarPermitido(usuario, tipo, "registrar_feedback", "consultas", req.IdConsulta,
                "Feedback registrado", http.Connection.RemoteIpAddress?.ToString());
            return Results.Created($"/api/feedback/{feedback.IdFeedback}", feedback);
        });
    }
}

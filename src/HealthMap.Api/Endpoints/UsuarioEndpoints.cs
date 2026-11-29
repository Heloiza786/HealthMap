using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;
using HealthMap.Domain.Services;
using HealthMap.Api.Dtos;
using HealthMap.Api.Middleware;

namespace HealthMap.Api.Endpoints;

public static class UsuarioEndpoints
{
    public static void MapUsuarioEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/usuarios");

        // Apenas administrador lista usuários.
        group.MapGet("/", (IUsuarioRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
            {
                auditoria.RegistrarNegado(usuario, acesso.TipoDoUsuario(usuario!), "listar_usuarios", "usuarios", null,
                    "Apenas administradores podem listar usuários", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: apenas administradores podem listar usuários." }, statusCode: StatusCodes.Status403Forbidden);
            }

            auditoria.RegistrarPermitido(usuario, TiposUsuario.Admin, "listar_usuarios", "usuarios", null,
                "Listagem de usuários", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(repo.GetAll().Select(UsuarioResponse.From));
        });

        // Usuário pode ver o próprio cadastro; administrador vê qualquer um.
        group.MapGet("/{id}", (string id, IUsuarioRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var alvo = repo.GetById(id);
            if (alvo is null) return Results.NotFound(new { error = "Usuário não encontrado." });

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (usuario!.IdUsuario != id && !acesso.EhAdmin(usuario))
            {
                auditoria.RegistrarNegado(usuario, tipo, "ver_usuario", "usuarios", id,
                    "Usuário tentou acessar cadastro de terceiro", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: você só pode visualizar o próprio cadastro." }, statusCode: StatusCodes.Status403Forbidden);
            }

            return Results.Ok(UsuarioResponse.From(alvo));
        });

        group.MapPut("/{id}", (string id, AtualizarUsuarioRequest req, IUsuarioRepository repo, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (usuario!.IdUsuario != id && !acesso.EhAdmin(usuario))
            {
                auditoria.RegistrarNegado(usuario, tipo, "atualizar_usuario", "usuarios", id,
                    "Usuário tentou alterar cadastro de terceiro", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: você só pode alterar o próprio cadastro." }, statusCode: StatusCodes.Status403Forbidden);
            }

            var atual = repo.GetById(id);
            if (atual is null) return Results.NotFound(new { error = "Usuário não encontrado." });

            var emailOutro = repo.GetByEmail(req.Email);
            if (emailOutro is not null && emailOutro.IdUsuario != id)
                return Results.Conflict(new { error = "E-mail já cadastrado." });

            var cpfOutro = repo.GetByCpf(req.Cpf);
            if (cpfOutro is not null && cpfOutro.IdUsuario != id)
                return Results.Conflict(new { error = "CPF já cadastrado." });

            if (!string.IsNullOrWhiteSpace(req.Senha))
            {
                if (req.Senha != req.ConfirmarSenha)
                    return Results.BadRequest(new { error = "As senhas não conferem." });
                if (req.Senha.Length < 8)
                    return Results.BadRequest(new { error = "A senha deve ter pelo menos 8 caracteres." });
            }

            atual.Nome = req.Nome.Trim();
            atual.Email = req.Email.Trim();
            atual.Cpf = req.Cpf.Trim();
            atual.Telefone = req.Telefone?.Trim() ?? string.Empty;
            atual.DataNascimento = req.DataNascimento;
            if (!string.IsNullOrWhiteSpace(req.Senha))
                atual.SenhaHash = PasswordHasher.Hash(req.Senha);
            repo.Update(atual);

            auditoria.RegistrarPermitido(usuario, tipo, "atualizar_usuario", "usuarios", id,
                "Cadastro atualizado", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(UsuarioResponse.From(atual));
        });
    }

    public static void MapEspecialidadeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/especialidades");
        group.AddEndpointFilter<ValidationEndpointFilter>();

        group.MapGet("/", (IEspecialidadeRepository repo, HttpContext http) =>
        {
            var (_, erro) = http.ExigirAutenticado();
            return erro is not null ? erro : Results.Ok(repo.GetAll());
        });

        group.MapPost("/", (Especialidade esp, IEspecialidadeRepository repo, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
            {
                auditoria.RegistrarNegado(usuario, acesso.TipoDoUsuario(usuario!), "criar_especialidade", "especialidades", null,
                    "Apenas administradores podem criar especialidades", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: apenas administradores podem criar especialidades." }, statusCode: StatusCodes.Status403Forbidden);
            }

            if (string.IsNullOrWhiteSpace(esp.Nome))
                return Results.BadRequest(new { error = "O nome da especialidade é obrigatório." });

            if (repo.GetByNome(esp.Nome) is not null)
                return Results.Conflict(new { error = "Já existe especialidade com este nome." });

            var nova = repo.Add(esp);
            return Results.Created($"/api/especialidades/{nova.IdEspecialidade}", nova);
        });
    }

    public static void MapMedicoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/medicos");
        group.AddEndpointFilter<ValidationEndpointFilter>();

        group.MapGet("/", (IMedicoRepository repo, HttpContext http) =>
        {
            var (_, erro) = http.ExigirAutenticado();
            return erro is not null ? erro : Results.Ok(repo.GetAll());
        });

        group.MapGet("/{id}", (string id, IMedicoRepository repo, HttpContext http) =>
        {
            var (_, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var m = repo.GetById(id);
            return m is null ? Results.NotFound(new { error = "Médico não encontrado." }) : Results.Ok(m);
        });

        group.MapPost("/", (Medico medico, IMedicoRepository repo, IUsuarioRepository usuarios, IEspecialidadeRepository especialidades,
            HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
            {
                auditoria.RegistrarNegado(usuario, acesso.TipoDoUsuario(usuario!), "criar_medico", "medicos", null,
                    "Apenas administradores podem cadastrar médicos", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: apenas administradores podem cadastrar médicos." }, statusCode: StatusCodes.Status403Forbidden);
            }

            if (string.IsNullOrWhiteSpace(medico.Crm))
                return Results.BadRequest(new { error = "CRM é obrigatório." });

            if (repo.GetByCrm(medico.Crm) is not null)
                return Results.Conflict(new { error = "CRM já cadastrado." });

            if (string.IsNullOrWhiteSpace(medico.IdUsuario))
                return Results.BadRequest(new { error = "IdUsuario é obrigatório." });

            if (usuarios.GetById(medico.IdUsuario) is null)
                return Results.BadRequest(new { error = "Usuário não encontrado para o médico." });

            if (string.IsNullOrWhiteSpace(medico.IdEspecialidade))
                return Results.BadRequest(new { error = "IdEspecialidade é obrigatório." });

            if (especialidades.GetById(medico.IdEspecialidade) is null)
                return Results.BadRequest(new { error = "Especialidade não encontrada." });

            var novo = repo.Add(medico);
            return Results.Created($"/api/medicos/{novo.IdUsuario}", novo);
        });

        group.MapPut("/{id}", (string id, Medico medico, IMedicoRepository repo, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.EhAdmin(usuario!) && usuario!.IdUsuario != id)
            {
                auditoria.RegistrarNegado(usuario, tipo, "atualizar_medico", "medicos", id,
                    "Apenas administradores ou o próprio médico podem alterar o cadastro", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado." }, statusCode: StatusCodes.Status403Forbidden);
            }

            if (repo.GetById(id) is null)
                return Results.NotFound(new { error = "Médico não encontrado." });

            if (string.IsNullOrWhiteSpace(medico.Crm))
                return Results.BadRequest(new { error = "CRM é obrigatório." });

            medico.IdUsuario = id;
            repo.Update(medico);
            return Results.NoContent();
        });

        group.MapDelete("/{id}", (string id, IMedicoRepository repo, IUsuarioRepository usuarios, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
            {
                auditoria.RegistrarNegado(usuario, acesso.TipoDoUsuario(usuario!), "excluir_medico", "medicos", id,
                    "Apenas administradores podem excluir médicos", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: apenas administradores podem excluir médicos." }, statusCode: StatusCodes.Status403Forbidden);
            }

            if (repo.GetById(id) is null) return Results.NotFound(new { error = "Médico não encontrado." });
            repo.Delete(id);
            usuarios.Delete(id);
            return Results.NoContent();
        });
    }

    public static void MapPacienteEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/pacientes");
        group.AddEndpointFilter<ValidationEndpointFilter>();

        // Médico vê somente pacientes com vínculo de atendimento (consultas);
        // paciente vê apenas o próprio cadastro.
        group.MapGet("/", (IPacienteRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            var pacientes = acesso.FiltrarPacientes(usuario!, repo.GetAll());
            auditoria.RegistrarPermitido(usuario, tipo, "listar_pacientes", "pacientes", null,
                "Listagem de pacientes filtrada conforme o perfil", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(pacientes);
        });

        // Bloqueio de prontuários: médico só acessa pacientes com os quais
        // possui vínculo de atendimento; tentativas negadas são auditadas.
        group.MapGet("/{id}", (string id, IPacienteRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var p = repo.GetById(id);
            if (p is null) return Results.NotFound(new { error = "Paciente não encontrado." });

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.PodeVerPaciente(usuario!, id))
            {
                auditoria.RegistrarNegado(usuario, tipo, "ver_prontuario", "pacientes", id,
                    "Médico tentou acessar paciente sem vínculo de atendimento", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: você não possui vínculo de atendimento com este paciente." }, statusCode: StatusCodes.Status403Forbidden);
            }

            auditoria.RegistrarPermitido(usuario, tipo, "ver_prontuario", "pacientes", id,
                "Prontuário acessado por usuário autorizado", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(p);
        });

        // Histórico médico (prontuário) do paciente.
        group.MapGet("/{id}/historico", (string id, IHistoricoMedicoRepository historicos, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.PodeVerPaciente(usuario!, id))
            {
                auditoria.RegistrarNegado(usuario, tipo, "ver_historico", "pacientes", id,
                    "Médico tentou acessar histórico de paciente sem vínculo", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: você não possui vínculo de atendimento com este paciente." }, statusCode: StatusCodes.Status403Forbidden);
            }

            auditoria.RegistrarPermitido(usuario, tipo, "ver_historico", "pacientes", id,
                "Histórico médico acessado por usuário autorizado", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(historicos.GetByPaciente(id));
        });

        group.MapPost("/", (Paciente paciente, IPacienteRepository repo, IUsuarioRepository usuarios, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
            {
                auditoria.RegistrarNegado(usuario, acesso.TipoDoUsuario(usuario!), "criar_paciente", "pacientes", null,
                    "Apenas administradores podem cadastrar pacientes manualmente", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: use o fluxo de cadastro de paciente." }, statusCode: StatusCodes.Status403Forbidden);
            }

            if (string.IsNullOrWhiteSpace(paciente.IdUsuario))
                return Results.BadRequest(new { error = "IdUsuario é obrigatório." });

            if (usuarios.GetById(paciente.IdUsuario) is null)
                return Results.BadRequest(new { error = "Usuário não encontrado para o paciente." });

            var novo = repo.Add(paciente);
            return Results.Created($"/api/pacientes/{novo.IdUsuario}", novo);
        });

        group.MapPut("/{id}", (string id, Paciente paciente, IPacienteRepository repo, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (!acesso.EhAdmin(usuario!) && usuario!.IdUsuario != id)
            {
                auditoria.RegistrarNegado(usuario, tipo, "atualizar_paciente", "pacientes", id,
                    "Apenas administradores ou o próprio paciente podem alterar o cadastro", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado." }, statusCode: StatusCodes.Status403Forbidden);
            }

            if (repo.GetById(id) is null) return Results.NotFound(new { error = "Paciente não encontrado." });
            paciente.IdUsuario = id;
            repo.Update(paciente);
            return Results.NoContent();
        });

        group.MapDelete("/{id}", (string id, IPacienteRepository repo, IUsuarioRepository usuarios, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
            {
                auditoria.RegistrarNegado(usuario, acesso.TipoDoUsuario(usuario!), "excluir_paciente", "pacientes", id,
                    "Apenas administradores podem excluir pacientes", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: apenas administradores podem excluir pacientes." }, statusCode: StatusCodes.Status403Forbidden);
            }

            if (repo.GetById(id) is null) return Results.NotFound(new { error = "Paciente não encontrado." });
            repo.Delete(id);
            usuarios.Delete(id);
            return Results.NoContent();
        });
    }

    public static void MapSecretariaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/secretarias");

        group.MapGet("/", (ISecretariaRepository repo, HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
            {
                auditoria.RegistrarNegado(usuario, acesso.TipoDoUsuario(usuario!), "listar_secretarias", "secretarias", null,
                    "Apenas administradores podem listar secretárias", http.Connection.RemoteIpAddress?.ToString());
                return Results.Json(new { error = "Acesso negado: apenas administradores podem listar secretárias." }, statusCode: StatusCodes.Status403Forbidden);
            }

            return Results.Ok(repo.GetAll());
        });

        group.MapGet("/{id}", (string id, ISecretariaRepository repo, HttpContext http, ControleAcessoService acesso) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            if (usuario!.IdUsuario != id && !acesso.EhAdmin(usuario))
                return Results.Json(new { error = "Acesso negado." }, statusCode: StatusCodes.Status403Forbidden);

            var s = repo.GetById(id);
            return s is null ? Results.NotFound(new { error = "Secretaria não encontrada." }) : Results.Ok(s);
        });

        group.MapPut("/{id}", (string id, Secretaria secretaria, ISecretariaRepository repo, HttpContext http,
            ControleAcessoService acesso) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            if (usuario!.IdUsuario != id && !acesso.EhAdmin(usuario))
                return Results.Json(new { error = "Acesso negado." }, statusCode: StatusCodes.Status403Forbidden);

            if (repo.GetById(id) is null) return Results.NotFound(new { error = "Secretaria não encontrada." });
            secretaria.IdUsuario = id;
            repo.Update(secretaria);
            return Results.NoContent();
        });

        group.MapDelete("/{id}", (string id, ISecretariaRepository repo, IUsuarioRepository usuarios, HttpContext http,
            ControleAcessoService acesso) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;
            if (!acesso.EhAdmin(usuario!))
                return Results.Json(new { error = "Acesso negado: apenas administradores podem excluir secretárias." }, statusCode: StatusCodes.Status403Forbidden);

            if (repo.GetById(id) is null) return Results.NotFound(new { error = "Secretaria não encontrada." });
            repo.Delete(id);
            usuarios.Delete(id);
            return Results.NoContent();
        });
    }

    // ── Auditoria (Aula 11) e direitos do titular (Aula 12 — LGPD) ──
    public static void MapAuditoriaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/auditoria", (IRegistroAuditoriaRepository repo, HttpContext http,
            ControleAcessoService acesso, AuditoriaService auditoria) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var tipo = acesso.TipoDoUsuario(usuario!);
            if (tipo == TiposUsuario.Admin)
                return Results.Ok(repo.GetAll());

            if (tipo == TiposUsuario.Medico)
                return Results.Ok(repo.GetByUsuario(usuario!.IdUsuario));

            auditoria.RegistrarNegado(usuario, tipo, "ver_auditoria", "auditoria", null,
                "Apenas administradores e médicos acessam a auditoria", http.Connection.RemoteIpAddress?.ToString());
            return Results.Json(new { error = "Acesso negado." }, statusCode: StatusCodes.Status403Forbidden);
        });
    }

    public static void MapLgpdEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/lgpd/exportar", (HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria,
            IUsuarioRepository usuarios, IPacienteRepository pacientes, IMedicoRepository medicos,
            ISecretariaRepository secretarias, IConsultaRepository consultas, IHistoricoMedicoRepository historicos,
            IFeedbackRepository feedbacks, IRegistroAuditoriaRepository registros) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            var exportacao = new
            {
                exportadoEm = DateTime.UtcNow,
                usuario = UsuarioResponse.From(usuario!),
                perfil = new
                {
                    paciente = pacientes.GetById(usuario!.IdUsuario),
                    medico = medicos.GetById(usuario.IdUsuario),
                    secretaria = secretarias.GetById(usuario.IdUsuario),
                },
                consultas = acesso.FiltrarConsultas(usuario, consultas.GetAll()),
                historicoMedico = acesso.PodeVerPaciente(usuario, usuario.IdUsuario) ? historicos.GetByPaciente(usuario.IdUsuario) : Enumerable.Empty<HistoricoMedico>(),
                feedbacks = feedbacks.GetAll().Where(f => consultas.GetByPaciente(usuario.IdUsuario).Any(c => c.IdConsulta == f.IdConsulta)),
                registrosAuditoria = registros.GetByUsuario(usuario.IdUsuario),
            };

            auditoria.RegistrarPermitido(usuario, acesso.TipoDoUsuario(usuario), "exportar_dados", "lgpd", usuario.IdUsuario,
                "Titular exportou os próprios dados (LGPD, art. 18)", http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(exportacao);
        });

        app.MapPost("/api/lgpd/anonimizar", (HttpContext http, ControleAcessoService acesso, AuditoriaService auditoria,
            IUsuarioRepository usuarios, ISessaoRepository sessoes) =>
        {
            var (usuario, erro) = http.ExigirAutenticado();
            if (erro is not null) return erro;

            // Anonimização (LGPD, art. 18, VI): remove os dados pessoais
            // identificáveis e revoga todas as sessões da conta.
            usuario!.Nome = "[removido]";
            usuario.Email = $"removido-{usuario.IdUsuario}@anonimo.local";
            usuario.Cpf = string.Empty;
            usuario.Telefone = string.Empty;
            usuario.DataNascimento = null;
            usuario.SenhaHash = PasswordHasher.Hash(TokenSeguranca.GerarToken());
            usuario.Ativo = false;
            usuarios.Update(usuario);
            sessoes.RevogarTodasDoUsuario(usuario.IdUsuario, DateTime.UtcNow);

            auditoria.Registrar(null, null, "anonimizar_dados", "lgpd", usuario.IdUsuario,
                permitido: true, motivo: "Titular solicitou anonimização dos dados",
                ipOrigem: http.Connection.RemoteIpAddress?.ToString());
            return Results.Ok(new { success = true, message = "Seus dados pessoais foram anonimizados e a conta foi desativada." });
        });
    }
}

using System.Net.Mail;
using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;

namespace HealthMap.Domain.Services;

/// <summary>Opções de configuração dos fluxos de conta.</summary>
public record ContaOpcoes
{
    public int TamanhoMinimoSenha { get; init; } = 8;
    public TimeSpan ExpiracaoConfirmacaoEmail { get; init; } = TimeSpan.FromHours(24);
    public TimeSpan ExpiracaoResetSenha { get; init; } = TimeSpan.FromHours(1);
    public TimeSpan IntervaloMinimoReenvio { get; init; } = TimeSpan.FromSeconds(60);
    public string BaseUrlConfirmacaoEmail { get; init; } = "http://localhost:5177";
    public string BaseUrlRedefinicaoSenha { get; init; } = "http://localhost:5177";
}

public record DadosRegistroPaciente(
    string Nome, string Email, string Senha, string ConfirmarSenha,
    string Cpf, string Telefone, DateTime? DataNascimento,
    string PlanoSaude, string Endereco, bool ConsentimentoLgpd);

public record DadosRegistroMedico(
    string Nome, string Email, string Senha, string ConfirmarSenha,
    string Cpf, string Telefone, DateTime? DataNascimento,
    string Crm, string Especialidade, bool ConsentimentoLgpd);

public record DadosRegistroSecretaria(
    string Nome, string Email, string Senha, string ConfirmarSenha,
    string Cpf, string Telefone, DateTime? DataNascimento,
    string TurnoTrabalho, bool ConsentimentoLgpd);

public record ResultadoRegistro(bool Sucesso, Usuario? Usuario, string? TokenConfirmacao, string? Erro);
public record ResultadoTokenConta(bool Sucesso, string? Token, string? Erro, bool Enviado = true);
public record ResultadoOperacao(bool Sucesso, string? Mensagem, string? Erro);

/// <summary>
/// Fluxos de conta: cadastro com confirmação de senha, confirmação de
/// e-mail por token de uso único (Aula 13) e redefinição de senha por
/// e-mail (Aula 14). As senhas são persistidas apenas como hash PBKDF2.
/// </summary>
public class ContaService
{
    public const string TipoTokenConfirmacao = "confirmacao_email";
    public const string TipoTokenReset = "reset_senha";

    private const string MensagemGenericaConfirmacao = "Se o e-mail existir no sistema e ainda não tiver sido confirmado, você receberá um novo link de confirmação.";
    private const string MensagemGenericaReset = "Se o e-mail existir no sistema, você receberá um link para redefinir sua senha.";

    private readonly IUsuarioRepository _usuarios;
    private readonly IPacienteRepository _pacientes;
    private readonly IMedicoRepository _medicos;
    private readonly ISecretariaRepository _secretarias;
    private readonly IEspecialidadeRepository _especialidades;
    private readonly ITokenContaRepository _tokens;
    private readonly ISessaoRepository _sessoes;
    private readonly IEmailSender _email;
    private readonly TimeProvider _clock;
    private readonly ContaOpcoes _opcoes;

    public ContaService(
        IUsuarioRepository usuarios,
        IPacienteRepository pacientes,
        IMedicoRepository medicos,
        ISecretariaRepository secretarias,
        IEspecialidadeRepository especialidades,
        ITokenContaRepository tokens,
        ISessaoRepository sessoes,
        IEmailSender email,
        TimeProvider clock,
        ContaOpcoes opcoes)
    {
        _usuarios = usuarios;
        _pacientes = pacientes;
        _medicos = medicos;
        _secretarias = secretarias;
        _especialidades = especialidades;
        _tokens = tokens;
        _sessoes = sessoes;
        _email = email;
        _clock = clock;
        _opcoes = opcoes;
    }

    // ════════════════════════════════════════════════════════════════
    // Cadastro (Aula 13)
    // ════════════════════════════════════════════════════════════════

    public async Task<ResultadoRegistro> RegistrarPacienteAsync(DadosRegistroPaciente d)
    {
        var validacao = ValidarCadastroComum(d.Nome, d.Email, d.Senha, d.ConfirmarSenha, d.Cpf, d.ConsentimentoLgpd);
        if (!validacao.Sucesso) return new ResultadoRegistro(false, null, null, validacao.Erro);

        var id = Guid.NewGuid().ToString();
        var usuario = new Usuario
        {
            IdUsuario = id,
            Nome = d.Nome.Trim(),
            Email = d.Email.Trim().ToLowerInvariant(),
            SenhaHash = PasswordHasher.Hash(d.Senha),
            Cpf = d.Cpf.Trim(),
            Telefone = d.Telefone?.Trim() ?? string.Empty,
            DataNascimento = d.DataNascimento,
            EmailConfirmado = false,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = _clock.GetUtcNow().UtcDateTime,
            CriadoEm = _clock.GetUtcNow().UtcDateTime,
        };

        _usuarios.Add(usuario);
        _pacientes.Add(new Paciente { IdUsuario = id, PlanoSaude = d.PlanoSaude?.Trim() ?? string.Empty, Endereco = d.Endereco?.Trim() ?? string.Empty });

        var token = await EmitirTokenConfirmacaoAsync(usuario);
        return new ResultadoRegistro(true, usuario, token, null);
    }

    public async Task<ResultadoRegistro> RegistrarMedicoAsync(DadosRegistroMedico d)
    {
        var validacao = ValidarCadastroComum(d.Nome, d.Email, d.Senha, d.ConfirmarSenha, d.Cpf, d.ConsentimentoLgpd);
        if (!validacao.Sucesso) return new ResultadoRegistro(false, null, null, validacao.Erro);

        if (string.IsNullOrWhiteSpace(d.Crm))
            return new ResultadoRegistro(false, null, null, "CRM é obrigatório.");
        if (string.IsNullOrWhiteSpace(d.Especialidade))
            return new ResultadoRegistro(false, null, null, "Especialidade é obrigatória.");
        if (_medicos.GetByCrm(d.Crm.Trim()) is not null)
            return new ResultadoRegistro(false, null, null, "CRM já cadastrado.");

        var especialidade = _especialidades.GetByNome(d.Especialidade.Trim());
        especialidade ??= _especialidades.Add(new Especialidade { Nome = d.Especialidade.Trim() });

        var id = Guid.NewGuid().ToString();
        var usuario = new Usuario
        {
            IdUsuario = id,
            Nome = d.Nome.Trim(),
            Email = d.Email.Trim().ToLowerInvariant(),
            SenhaHash = PasswordHasher.Hash(d.Senha),
            Cpf = d.Cpf.Trim(),
            Telefone = d.Telefone?.Trim() ?? string.Empty,
            DataNascimento = d.DataNascimento,
            EmailConfirmado = false,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = _clock.GetUtcNow().UtcDateTime,
            CriadoEm = _clock.GetUtcNow().UtcDateTime,
        };

        _usuarios.Add(usuario);
        _medicos.Add(new Medico { IdUsuario = id, IdEspecialidade = especialidade.IdEspecialidade, Crm = d.Crm.Trim() });

        var token = await EmitirTokenConfirmacaoAsync(usuario);
        return new ResultadoRegistro(true, usuario, token, null);
    }

    public async Task<ResultadoRegistro> RegistrarSecretariaAsync(DadosRegistroSecretaria d)
    {
        var validacao = ValidarCadastroComum(d.Nome, d.Email, d.Senha, d.ConfirmarSenha, d.Cpf, d.ConsentimentoLgpd);
        if (!validacao.Sucesso) return new ResultadoRegistro(false, null, null, validacao.Erro);

        var id = Guid.NewGuid().ToString();
        var usuario = new Usuario
        {
            IdUsuario = id,
            Nome = d.Nome.Trim(),
            Email = d.Email.Trim().ToLowerInvariant(),
            SenhaHash = PasswordHasher.Hash(d.Senha),
            Cpf = d.Cpf.Trim(),
            Telefone = d.Telefone?.Trim() ?? string.Empty,
            DataNascimento = d.DataNascimento,
            EmailConfirmado = false,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = _clock.GetUtcNow().UtcDateTime,
            CriadoEm = _clock.GetUtcNow().UtcDateTime,
        };

        _usuarios.Add(usuario);
        _secretarias.Add(new Secretaria { IdUsuario = id, TurnoTrabalho = d.TurnoTrabalho?.Trim() ?? string.Empty });

        var token = await EmitirTokenConfirmacaoAsync(usuario);
        return new ResultadoRegistro(true, usuario, token, null);
    }

    // ════════════════════════════════════════════════════════════════
    // Confirmação de e-mail (Aula 13)
    // ════════════════════════════════════════════════════════════════

    public ResultadoOperacao ConfirmarEmail(string token)
    {
        var (sucesso, erro, tokenConta, usuario) = ValidarToken(token, TipoTokenConfirmacao,
            invalido: "Link de confirmação inválido ou já utilizado.",
            expirado: "Link de confirmação expirado. Solicite um novo link.");

        if (!sucesso || tokenConta is null || usuario is null)
            return new ResultadoOperacao(false, null, erro);

        if (!usuario.EmailConfirmado)
        {
            usuario.EmailConfirmado = true;
            _usuarios.Update(usuario);
        }

        tokenConta.UsadoEm = _clock.GetUtcNow().UtcDateTime;
        _tokens.Update(tokenConta);

        InvalidarTokensPendentes(usuario.IdUsuario, TipoTokenConfirmacao);
        return new ResultadoOperacao(true, "E-mail confirmado com sucesso! Você já pode fazer login.", null);
    }

    public async Task<ResultadoTokenConta> ReenviarConfirmacaoAsync(string email)
    {
        var usuario = _usuarios.GetByEmail(email.Trim());
        if (usuario is null || usuario.EmailConfirmado)
            return new ResultadoTokenConta(true, null, null, Enviado: false);

        var agora = _clock.GetUtcNow().UtcDateTime;
        var pendentes = _tokens.GetPendentesByUsuario(usuario.IdUsuario, TipoTokenConfirmacao).ToList();
        if (pendentes.Any(t => agora - t.CriadoEm < _opcoes.IntervaloMinimoReenvio))
            return new ResultadoTokenConta(true, null, null, Enviado: false);

        var token = await EmitirTokenConfirmacaoAsync(usuario);
        return new ResultadoTokenConta(true, token, null, Enviado: true);
    }

    // ════════════════════════════════════════════════════════════════
    // Redefinição de senha (Aula 14)
    // ════════════════════════════════════════════════════════════════

    public async Task<ResultadoTokenConta> SolicitarResetSenhaAsync(string email)
    {
        var usuario = _usuarios.GetByEmail(email.Trim());
        if (usuario is null || !usuario.Ativo)
            return new ResultadoTokenConta(true, null, null, Enviado: false);

        var token = await EmitirTokenResetAsync(usuario);
        return new ResultadoTokenConta(true, token, null, Enviado: true);
    }

    public (bool Sucesso, string? Erro, string? EmailMascarado) ValidarTokenReset(string token)
    {
        var (sucesso, erro, _, usuario) = ValidarToken(token, TipoTokenReset,
            invalido: "Token inválido ou já utilizado.",
            expirado: "Token expirado. Solicite um novo link de redefinição.");

        return sucesso && usuario is not null
            ? (true, null, MascararEmail(usuario.Email))
            : (false, erro, null);
    }

    public ResultadoOperacao RedefinirSenha(string token, string novaSenha, string confirmarSenha)
    {
        var (sucesso, erro, tokenConta, usuario) = ValidarToken(token, TipoTokenReset,
            invalido: "Token inválido ou já utilizado.",
            expirado: "Token expirado. Solicite um novo link de redefinição.");

        if (!sucesso || tokenConta is null || usuario is null)
            return new ResultadoOperacao(false, null, erro);

        if (string.IsNullOrEmpty(novaSenha) || novaSenha.Length < _opcoes.TamanhoMinimoSenha)
            return new ResultadoOperacao(false, null, $"A senha deve ter pelo menos {_opcoes.TamanhoMinimoSenha} caracteres.");

        if (novaSenha != confirmarSenha)
            return new ResultadoOperacao(false, null, "As senhas não conferem.");

        usuario.SenhaHash = PasswordHasher.Hash(novaSenha);
        _usuarios.Update(usuario);

        tokenConta.UsadoEm = _clock.GetUtcNow().UtcDateTime;
        _tokens.Update(tokenConta);

        // Invalida as demais sessões: a redefinição de senha derruba logins antigos.
        _sessoes.RevogarTodasDoUsuario(usuario.IdUsuario, _clock.GetUtcNow().UtcDateTime);

        return new ResultadoOperacao(true, "Senha redefinida com sucesso!", null);
    }

    // ════════════════════════════════════════════════════════════════
    // Helpers
    // ════════════════════════════════════════════════════════════════

    private ResultadoOperacao ValidarCadastroComum(string nome, string email, string senha, string confirmarSenha, string cpf, bool consentimentoLgpd)
    {
        if (string.IsNullOrWhiteSpace(nome))
            return new ResultadoOperacao(false, null, "O nome é obrigatório.");

        if (string.IsNullOrWhiteSpace(email) || !EmailValido(email))
            return new ResultadoOperacao(false, null, "E-mail inválido.");

        if (_usuarios.GetByEmail(email) is not null)
            return new ResultadoOperacao(false, null, "E-mail já cadastrado.");

        if (string.IsNullOrEmpty(senha) || senha.Length < _opcoes.TamanhoMinimoSenha)
            return new ResultadoOperacao(false, null, $"A senha deve ter pelo menos {_opcoes.TamanhoMinimoSenha} caracteres.");

        if (senha != confirmarSenha)
            return new ResultadoOperacao(false, null, "As senhas não conferem.");

        if (string.IsNullOrWhiteSpace(cpf))
            return new ResultadoOperacao(false, null, "CPF é obrigatório.");

        if (_usuarios.GetByCpf(cpf.Trim()) is not null)
            return new ResultadoOperacao(false, null, "CPF já cadastrado.");

        if (!consentimentoLgpd)
            return new ResultadoOperacao(false, null, "É necessário aceitar o aviso de privacidade (LGPD) para criar a conta.");

        return new ResultadoOperacao(true, null, null);
    }

    private static bool EmailValido(string email) =>
        MailAddress.TryCreate(email.Trim(), out var endereco) &&
        endereco.Address == email.Trim() &&
        email.Trim().Contains('@') &&
        !email.Trim().Contains(' ');

    private async Task<string> EmitirTokenConfirmacaoAsync(Usuario usuario)
    {
        var token = TokenSeguranca.GerarToken();
        _tokens.Add(new TokenConta
        {
            IdUsuario = usuario.IdUsuario,
            Tipo = TipoTokenConfirmacao,
            TokenHash = TokenSeguranca.Hash(token),
            CriadoEm = _clock.GetUtcNow().UtcDateTime,
            ExpiraEm = _clock.GetUtcNow().UtcDateTime.Add(_opcoes.ExpiracaoConfirmacaoEmail),
        });

        var link = $"{_opcoes.BaseUrlConfirmacaoEmail.TrimEnd('/')}/pages/ConfirmarEmail/ConfirmarEmail.html?token={Uri.EscapeDataString(token)}";
        var corpo = $"Olá, {usuario.Nome}!\n\nConfirme seu e-mail clicando no link abaixo (válido por 24 horas):\n{link}\n\nSe você não criou esta conta, ignore esta mensagem.";
        var html = $"<p>Olá, <strong>{usuario.Nome}</strong>!</p><p>Confirme seu e-mail clicando no link abaixo (válido por 24 horas):</p><p><a href=\"{link}\">{link}</a></p><p>Se você não criou esta conta, ignore esta mensagem.</p>";

        await _email.EnviarAsync(usuario.Email, "HealthMap — Confirme seu e-mail", corpo, html);
        return token;
    }

    private async Task<string> EmitirTokenResetAsync(Usuario usuario)
    {
        var token = TokenSeguranca.GerarToken();
        _tokens.Add(new TokenConta
        {
            IdUsuario = usuario.IdUsuario,
            Tipo = TipoTokenReset,
            TokenHash = TokenSeguranca.Hash(token),
            CriadoEm = _clock.GetUtcNow().UtcDateTime,
            ExpiraEm = _clock.GetUtcNow().UtcDateTime.Add(_opcoes.ExpiracaoResetSenha),
        });

        var link = $"{_opcoes.BaseUrlRedefinicaoSenha.TrimEnd('/')}/pages/RedefinirSenha/RedefinirSenha.html?token={Uri.EscapeDataString(token)}";
        var corpo = $"Olá, {usuario.Nome}!\n\nRecebemos um pedido de redefinição de senha. Use o link abaixo (válido por 1 hora):\n{link}\n\nSe você não solicitou, ignore esta mensagem.";
        var html = $"<p>Olá, <strong>{usuario.Nome}</strong>!</p><p>Recebemos um pedido de redefinição de senha. Use o link abaixo (válido por 1 hora):</p><p><a href=\"{link}\">{link}</a></p><p>Se você não solicitou, ignore esta mensagem.</p>";

        await _email.EnviarAsync(usuario.Email, "HealthMap — Redefinição de senha", corpo, html);
        return token;
    }

    private (bool Sucesso, string? Erro, TokenConta? Token, Usuario? Usuario) ValidarToken(
        string token, string tipo, string invalido, string expirado)
    {
        if (string.IsNullOrWhiteSpace(token))
            return (false, invalido, null, null);

        var tokenConta = _tokens.GetByTokenHash(TokenSeguranca.Hash(token));
        if (tokenConta is null || tokenConta.Tipo != tipo || tokenConta.UsadoEm is not null)
            return (false, invalido, null, null);

        if (tokenConta.ExpiraEm <= _clock.GetUtcNow().UtcDateTime)
            return (false, expirado, null, null);

        var usuario = _usuarios.GetById(tokenConta.IdUsuario);
        if (usuario is null)
            return (false, invalido, null, null);

        return (true, null, tokenConta, usuario);
    }

    private void InvalidarTokensPendentes(string idUsuario, string tipo)
    {
        var agora = _clock.GetUtcNow().UtcDateTime;
        foreach (var token in _tokens.GetPendentesByUsuario(idUsuario, tipo))
        {
            token.UsadoEm = agora;
            _tokens.Update(token);
        }
    }

    private static string MascararEmail(string email)
    {
        var partes = email.Split('@');
        if (partes.Length != 2) return "***";
        var usuario = partes[0];
        var visivel = usuario.Length <= 2 ? usuario : usuario[..2];
        return $"{visivel}***@{partes[1]}";
    }
}

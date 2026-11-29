using HealthMap.Domain.Entities;
using HealthMap.Domain.Services;
using HealthMap.Domain.Tests.Fakes;
using Xunit;

namespace HealthMap.Domain.Tests;

/// <summary>
/// Aulas 13/14 — Regras de cadastro, confirmação de e-mail e redefinição
/// de senha no domínio (tokens de uso único, expiração e hash de senha).
/// </summary>
public class ContaServiceTests
{
    private static (ContaService Service, InMemoryUsuarioRepository Usuarios, InMemorySessaoRepository Sessoes,
        InMemoryTokenContaRepository Tokens, FakeEmailSender Email) CriarServico()
    {
        var usuarios = new InMemoryUsuarioRepository();
        var pacientes = new InMemoryPacienteRepository();
        var medicos = new InMemoryMedicoRepository();
        var secretarias = new InMemorySecretariaRepository();
        var especialidades = new InMemoryEspecialidadeRepository();
        var tokens = new InMemoryTokenContaRepository();
        var sessoes = new InMemorySessaoRepository();
        var email = new FakeEmailSender();
        var servico = new ContaService(
            usuarios, pacientes, medicos, secretarias, especialidades, tokens, sessoes,
            email, TimeProvider.System, new ContaOpcoes());

        return (servico, usuarios, sessoes, tokens, email);
    }

    private static DadosRegistroPaciente RegistroValido(string email = "novo@teste.com") =>
        new("Novo Paciente", email, "senha123", "senha123", "111.222.333-99",
            "(11) 90000-0000", null, "", "", true);

    [Fact]
    public async Task RegistrarPaciente_Valido_CriaUsuarioComEmailNaoConfirmado()
    {
        var (servico, usuarios, _, _, email) = CriarServico();

        var resultado = await servico.RegistrarPacienteAsync(RegistroValido());

        Assert.True(resultado.Sucesso);
        Assert.False(resultado.Usuario!.EmailConfirmado);
        Assert.True(resultado.Usuario.ConsentimentoLgpd);
        Assert.NotNull(resultado.Usuario.ConsentimentoLgpdEm);
        Assert.NotNull(resultado.TokenConfirmacao);
        Assert.NotEqual("senha123", resultado.Usuario.SenhaHash);
        Assert.True(PasswordHasher.Verify("senha123", resultado.Usuario.SenhaHash));
        Assert.Single(usuarios.GetAll());
        Assert.Single(email.Enviadas);
    }

    [Fact]
    public async Task RegistrarPaciente_SenhasDiferentes_RetornaErro()
    {
        var (servico, usuarios, _, _, _) = CriarServico();

        var resultado = await servico.RegistrarPacienteAsync(RegistroValido() with { ConfirmarSenha = "outra123" });

        Assert.False(resultado.Sucesso);
        Assert.Equal("As senhas não conferem.", resultado.Erro);
        Assert.Empty(usuarios.GetAll());
    }

    [Fact]
    public async Task RegistrarPaciente_SenhaCurta_RetornaErro()
    {
        var (servico, _, _, _, _) = CriarServico();

        var resultado = await servico.RegistrarPacienteAsync(RegistroValido() with { Senha = "123", ConfirmarSenha = "123" });

        Assert.False(resultado.Sucesso);
        Assert.Contains("pelo menos 8", resultado.Erro);
    }

    [Fact]
    public async Task RegistrarPaciente_EmailInvalido_RetornaErro()
    {
        var (servico, _, _, _, _) = CriarServico();

        var resultado = await servico.RegistrarPacienteAsync(RegistroValido(email: "email-invalido"));

        Assert.False(resultado.Sucesso);
        Assert.Equal("E-mail inválido.", resultado.Erro);
    }

    [Fact]
    public async Task RegistrarPaciente_EmailDuplicado_RetornaErro()
    {
        var (servico, usuarios, _, _, _) = CriarServico();
        await servico.RegistrarPacienteAsync(RegistroValido());

        var duplicado = await servico.RegistrarPacienteAsync(RegistroValido());

        Assert.False(duplicado.Sucesso);
        Assert.Equal("E-mail já cadastrado.", duplicado.Erro);
        Assert.Single(usuarios.GetAll());
    }

    [Fact]
    public async Task RegistrarPaciente_SemConsentimento_RetornaErro()
    {
        var (servico, _, _, _, _) = CriarServico();

        var resultado = await servico.RegistrarPacienteAsync(RegistroValido() with { ConsentimentoLgpd = false });

        Assert.False(resultado.Sucesso);
        Assert.Contains("LGPD", resultado.Erro);
    }

    [Fact]
    public async Task ConfirmarEmail_TokenValido_ConfirmaEMarcaUso()
    {
        var (servico, usuarios, _, tokens, _) = CriarServico();
        var registro = await servico.RegistrarPacienteAsync(RegistroValido());
        var token = registro.TokenConfirmacao!;

        var resultado = servico.ConfirmarEmail(token);

        Assert.True(resultado.Sucesso);
        Assert.True(usuarios.GetById(registro.Usuario!.IdUsuario)!.EmailConfirmado);

        var tokenConta = tokens.GetByTokenHash(TokenSeguranca.Hash(token));
        Assert.NotNull(tokenConta);
        Assert.NotNull(tokenConta!.UsadoEm);
    }

    [Fact]
    public async Task ConfirmarEmail_TokenReutilizado_RetornaErro()
    {
        var (servico, _, _, _, _) = CriarServico();
        var registro = await servico.RegistrarPacienteAsync(RegistroValido());
        var token = registro.TokenConfirmacao!;
        servico.ConfirmarEmail(token);

        var reuso = servico.ConfirmarEmail(token);

        Assert.False(reuso.Sucesso);
        Assert.Equal("Link de confirmação inválido ou já utilizado.", reuso.Erro);
    }

    [Fact]
    public async Task ConfirmarEmail_TokenExpirado_RetornaErroClaro()
    {
        var (servico, usuarios, _, tokens, _) = CriarServico();
        var registro = await servico.RegistrarPacienteAsync(RegistroValido());
        var token = registro.TokenConfirmacao!;

        var tokenConta = tokens.GetByTokenHash(TokenSeguranca.Hash(token))!;
        tokenConta.ExpiraEm = DateTime.UtcNow.AddHours(-1);
        tokens.Update(tokenConta);

        var resultado = servico.ConfirmarEmail(token);

        Assert.False(resultado.Sucesso);
        Assert.Equal("Link de confirmação expirado. Solicite um novo link.", resultado.Erro);
        Assert.False(usuarios.GetById(registro.Usuario!.IdUsuario)!.EmailConfirmado);
    }

    [Fact]
    public async Task SolicitarResetSenha_EmailInexistente_NaoEnviaNemGeraToken()
    {
        var (servico, _, _, tokens, email) = CriarServico();

        var resultado = await servico.SolicitarResetSenhaAsync("nao@existe.com");

        Assert.True(resultado.Sucesso); // anti-enumeração
        Assert.Null(resultado.Token);
        Assert.False(resultado.Enviado);
        Assert.Empty(tokens.GetAll());
        Assert.Empty(email.Enviadas);
    }

    [Fact]
    public async Task RedefinirSenha_TokenValido_AtualizaSenhaInvalidaTokenERevogaSessoes()
    {
        var (servico, usuarios, sessoes, tokens, _) = CriarServico();
        var registro = await servico.RegistrarPacienteAsync(RegistroValido());
        var usuario = registro.Usuario!;

        var sessaoAntiga = sessoes.Add(new Sessao
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = "sessao-antiga",
            ExpiraEm = DateTime.UtcNow.AddHours(1),
        });
        var reset = await servico.SolicitarResetSenhaAsync(usuario.Email);
        var token = reset.Token!;

        var resultado = servico.RedefinirSenha(token, "novaSenha123", "novaSenha123");

        Assert.True(resultado.Sucesso);
        Assert.True(PasswordHasher.Verify("novaSenha123", usuarios.GetById(usuario.IdUsuario)!.SenhaHash));
        Assert.NotNull(tokens.GetByTokenHash(TokenSeguranca.Hash(token))!.UsadoEm);
        Assert.NotNull(sessoes.GetById(sessaoAntiga.IdSessao)!.RevogadaEm);
    }

    [Fact]
    public async Task RedefinirSenha_TokenReutilizado_RetornaErro()
    {
        var (servico, _, _, _, _) = CriarServico();
        var registro = await servico.RegistrarPacienteAsync(RegistroValido());
        var reset = await servico.SolicitarResetSenhaAsync(registro.Usuario!.Email);
        servico.RedefinirSenha(reset.Token!, "novaSenha123", "novaSenha123");

        var reuso = servico.RedefinirSenha(reset.Token!, "outraSenha123", "outraSenha123");

        Assert.False(reuso.Sucesso);
        Assert.Equal("Token inválido ou já utilizado.", reuso.Erro);
    }

    [Fact]
    public async Task ValidarTokenReset_MascaraEmail()
    {
        var (servico, _, _, _, _) = CriarServico();
        var registro = await servico.RegistrarPacienteAsync(RegistroValido(email: "maria@teste.com"));
        var reset = await servico.SolicitarResetSenhaAsync("maria@teste.com");

        var (sucesso, erro, mascarado) = servico.ValidarTokenReset(reset.Token!);

        Assert.True(sucesso);
        Assert.Null(erro);
        Assert.Equal("ma***@teste.com", mascarado);
        Assert.DoesNotContain("maria", mascarado);
    }
}

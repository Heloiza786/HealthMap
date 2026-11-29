using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HealthMap.Api.Tests;

/// <summary>
/// Aula 13 — Cadastro com confirmação de senha e confirmação de e-mail:
/// validação de formato/unicidade, token temporário de uso único no
/// servidor e mensagens de erro claras.
/// </summary>
public class ContaApiTests : ApiTestBase
{
    private object RegistroPacienteValido(string email = "novo.paciente@teste.com", string cpf = "111.222.333-99",
        string senha = "senha123", string confirmarSenha = "senha123", bool consentimento = true) => new
    {
        nome = "Novo Paciente",
        email,
        senha,
        confirmarSenha,
        cpf,
        telefone = "(11) 90000-0000",
        dataNascimento = (DateTime?)new DateTime(1995, 4, 10),
        planoSaude = "",
        endereco = "",
        consentimentoLgpd = consentimento,
    };

    [Fact]
    public async Task Registrar_PacienteValido_Retorna201ComMensagemDeConfirmacao()
    {
        var response = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(false, json.GetProperty("emailConfirmado").GetBoolean());
        Assert.Contains("confirmação", json.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("_devToken").GetString()));
    }

    [Fact]
    public async Task Registrar_EmailDuplicado_Retorna400ComMensagemClara()
    {
        var response = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido(email: TestData.EmailPaciente));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("E-mail já cadastrado.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Registrar_EmailFormatoInvalido_Retorna400()
    {
        var response = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido(email: "email-invalido"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("E-mail inválido", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Registrar_SenhasDiferentes_Retorna400()
    {
        var response = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido(confirmarSenha: "outra-senha"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("As senhas não conferem.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Registrar_SenhaCurta_Retorna400()
    {
        var response = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido(senha: "123", confirmarSenha: "123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("pelo menos 8", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Registrar_SemConsentimentoLgpd_Retorna400()
    {
        var response = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido(consentimento: false));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("LGPD", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Login_AntesDeConfirmarEmail_Retorna403ComCodigo()
    {
        var registro = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido());
        var jsonRegistro = await ReadJsonAsync(registro);
        var email = "novo.paciente@teste.com";

        var response = await PostJsonAsync("/api/auth/login", new { email, senha = "senha123" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("EMAIL_NAO_CONFIRMADO", json.GetProperty("code").GetString());
        Assert.Contains("Confirme seu e-mail", json.GetProperty("error").GetString());
    }

    [Fact]
    public async Task ConfirmarEmail_TokenValido_ConfirmaELiberaLogin()
    {
        var registro = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido());
        var jsonRegistro = await ReadJsonAsync(registro);
        var token = jsonRegistro.GetProperty("_devToken").GetString()!;

        var confirmacao = await PostJsonAsync("/api/auth/confirmar-email", new { token });

        Assert.Equal(HttpStatusCode.OK, confirmacao.StatusCode);
        Assert.Contains("sucesso", (await ReadJsonAsync(confirmacao)).GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);

        var login = await PostJsonAsync("/api/auth/login", new { email = "novo.paciente@teste.com", senha = "senha123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task ConfirmarEmail_TokenReutilizado_Retorna400()
    {
        var registro = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido());
        var jsonRegistro = await ReadJsonAsync(registro);
        var token = jsonRegistro.GetProperty("_devToken").GetString()!;
        await PostJsonAsync("/api/auth/confirmar-email", new { token });

        var reuso = await PostJsonAsync("/api/auth/confirmar-email", new { token });

        Assert.Equal(HttpStatusCode.BadRequest, reuso.StatusCode);
        Assert.Contains("inválido ou já utilizado", await ReadErrorAsync(reuso));
    }

    [Fact]
    public async Task ConfirmarEmail_TokenInvalido_Retorna400ComMensagemClara()
    {
        var response = await PostJsonAsync("/api/auth/confirmar-email", new { token = "token-invalido" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Link de confirmação inválido", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task ConfirmarEmail_TokenExpirado_Retorna400ComMensagemClara()
    {
        // Registra e força a expiração do token diretamente no banco.
        var registro = await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido());
        var jsonRegistro = await ReadJsonAsync(registro);
        var token = jsonRegistro.GetProperty("_devToken").GetString()!;

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HealthMap.Infrastructure.Persistence.AppDbContext>();
            var hash = HealthMap.Domain.Services.TokenSeguranca.Hash(token);
            foreach (var tokenConta in db.TokensConta.Where(t => t.TokenHash == hash))
            {
                tokenConta.ExpiraEm = DateTime.UtcNow.AddHours(-1);
            }
            db.SaveChanges();
        }

        var response = await PostJsonAsync("/api/auth/confirmar-email", new { token });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("expirado", await ReadErrorAsync(response), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReenviarConfirmacao_EmailInexistente_RetornaMensagemGenerica()
    {
        var response = await PostJsonAsync("/api/auth/reenviar-confirmacao", new { email = "nao@existe.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.True(json.TryGetProperty("_devToken", out var dev) && dev.ValueKind == System.Text.Json.JsonValueKind.Null);
        Assert.Contains("Se o e-mail existir", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ReenviarConfirmacao_EmailNaoConfirmado_GeraNovoTokenValido()
    {
        await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido());

        // Remove o bloqueio de intervalo mínimo reenvelhecendo o token anterior.
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HealthMap.Infrastructure.Persistence.AppDbContext>();
            foreach (var tokenConta in db.TokensConta.Where(t => t.Tipo == "confirmacao_email"))
            {
                tokenConta.CriadoEm = DateTime.UtcNow.AddMinutes(-5);
            }
            db.SaveChanges();
        }

        var response = await PostJsonAsync("/api/auth/reenviar-confirmacao", new { email = "novo.paciente@teste.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        var novoToken = json.GetProperty("_devToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(novoToken));

        var confirmacao = await PostJsonAsync("/api/auth/confirmar-email", new { token = novoToken });
        Assert.Equal(HttpStatusCode.OK, confirmacao.StatusCode);
    }

    [Fact]
    public async Task ReenviarConfirmacao_RespeitaIntervaloMinimo_NaoGeraTokenImediato()
    {
        await PostJsonAsync("/api/auth/register-paciente", RegistroPacienteValido());

        var response = await PostJsonAsync("/api/auth/reenviar-confirmacao", new { email = "novo.paciente@teste.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("_devToken").ValueKind == System.Text.Json.JsonValueKind.Null);
    }
}

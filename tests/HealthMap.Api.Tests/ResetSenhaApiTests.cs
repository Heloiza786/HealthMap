using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HealthMap.Api.Tests;

/// <summary>
/// Aula 14 — Redefinição de senha por e-mail: token aleatório, temporário e
/// de uso único; mensagens anti-enumeração; invalidação após o uso e testes
/// de links expirados/inválidos.
/// </summary>
public class ResetSenhaApiTests : ApiTestBase
{
    [Fact]
    public async Task EsqueciSenha_EmailExistente_RetornaMensagemGenericaETokenDev()
    {
        var response = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Contains("Se o e-mail existir", json.GetProperty("message").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("_devToken").GetString()));
    }

    [Fact]
    public async Task EsqueciSenha_EmailInexistente_RetornaMesmaMensagemSemToken()
    {
        var existente = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });
        var inexistente = await PostJsonAsync("/api/auth/esqueci-senha", new { email = "nao@existe.com" });

        var jsonExistente = await ReadJsonAsync(existente);
        var jsonInexistente = await ReadJsonAsync(inexistente);

        // Anti-enumeração: mesma mensagem para ambos.
        Assert.Equal(jsonExistente.GetProperty("message").GetString(), jsonInexistente.GetProperty("message").GetString());
        Assert.True(jsonInexistente.GetProperty("_devToken").ValueKind == System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public async Task ValidarTokenReset_Valido_RetornaEmailMascarado()
    {
        var solicitacao = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });
        var token = (await ReadJsonAsync(solicitacao)).GetProperty("_devToken").GetString()!;

        var response = await GetAsync($"/api/auth/validar-token-reset?token={Uri.EscapeDataString(token)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("success").GetBoolean());
        Assert.Contains("***", json.GetProperty("emailMascarado").GetString());
    }

    [Fact]
    public async Task ValidarTokenReset_Invalido_Retorna400ComMensagemClara()
    {
        var response = await GetAsync("/api/auth/validar-token-reset?token=token-invalido");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Token inválido", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RedefinirSenha_TokenValido_AtualizaSenhaEInvalidaToken()
    {
        var solicitacao = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });
        var token = (await ReadJsonAsync(solicitacao)).GetProperty("_devToken").GetString()!;

        var response = await PostJsonAsync("/api/auth/redefinir-senha", new
        {
            token,
            novaSenha = "novaSenha123",
            confirmarSenha = "novaSenha123",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("sucesso", (await ReadJsonAsync(response)).GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);

        // Login com a senha nova funciona; com a antiga não.
        var loginNovo = await PostJsonAsync("/api/auth/login", new { email = TestData.EmailPaciente, senha = "novaSenha123" });
        Assert.Equal(HttpStatusCode.OK, loginNovo.StatusCode);

        var loginAntigo = await PostJsonAsync("/api/auth/login", new { email = TestData.EmailPaciente, senha = TestData.Senha });
        Assert.Equal(HttpStatusCode.Unauthorized, loginAntigo.StatusCode);

        // Token de uso único: reutilização falha.
        var reuso = await PostJsonAsync("/api/auth/redefinir-senha", new
        {
            token,
            novaSenha = "outraSenha123",
            confirmarSenha = "outraSenha123",
        });
        Assert.Equal(HttpStatusCode.BadRequest, reuso.StatusCode);
        Assert.Contains("Token inválido ou já utilizado", await ReadErrorAsync(reuso));
    }

    [Fact]
    public async Task RedefinirSenha_SenhasDiferentes_Retorna400()
    {
        var solicitacao = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });
        var token = (await ReadJsonAsync(solicitacao)).GetProperty("_devToken").GetString()!;

        var response = await PostJsonAsync("/api/auth/redefinir-senha", new
        {
            token,
            novaSenha = "novaSenha123",
            confirmarSenha = "diferente123",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("As senhas não conferem.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RedefinirSenha_SenhaCurta_Retorna400()
    {
        var solicitacao = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });
        var token = (await ReadJsonAsync(solicitacao)).GetProperty("_devToken").GetString()!;

        var response = await PostJsonAsync("/api/auth/redefinir-senha", new
        {
            token,
            novaSenha = "123",
            confirmarSenha = "123",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("pelo menos 8", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RedefinirSenha_TokenInvalido_Retorna400ComMensagemClara()
    {
        var response = await PostJsonAsync("/api/auth/redefinir-senha", new
        {
            token = "token-invalido",
            novaSenha = "novaSenha123",
            confirmarSenha = "novaSenha123",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Token inválido ou já utilizado", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RedefinirSenha_TokenExpirado_Retorna400ComMensagemClara()
    {
        var solicitacao = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });
        var token = (await ReadJsonAsync(solicitacao)).GetProperty("_devToken").GetString()!;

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

        var response = await PostJsonAsync("/api/auth/redefinir-senha", new
        {
            token,
            novaSenha = "novaSenha123",
            confirmarSenha = "novaSenha123",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Token expirado", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RedefinirSenha_RevogaSessoesAnteriores()
    {
        // Sessão anterior do paciente...
        var tokenSessaoAntiga = await LoginAsync(TestData.EmailPaciente, TestData.Senha);

        // ...é derrubada após a redefinição de senha.
        var solicitacao = await PostJsonAsync("/api/auth/esqueci-senha", new { email = TestData.EmailPaciente });
        var tokenReset = (await ReadJsonAsync(solicitacao)).GetProperty("_devToken").GetString()!;
        await PostJsonAsync("/api/auth/redefinir-senha", new
        {
            token = tokenReset,
            novaSenha = "novaSenha123",
            confirmarSenha = "novaSenha123",
        });

        var acessoComSessaoAntiga = await GetAsync("/api/consultas", tokenSessaoAntiga);
        Assert.Equal(HttpStatusCode.Unauthorized, acessoComSessaoAntiga.StatusCode);
    }
}

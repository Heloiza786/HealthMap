using System.Net;
using Xunit;

namespace HealthMap.Api.Tests;

/// <summary>
/// Aula 15 — Testes de segurança e controle de acesso (Aula 11):
/// isolamento entre médicos, bloqueio de acesso direto a registros de
/// outros médicos e registro de tentativas negadas na auditoria.
/// </summary>
public class SegurancaApiTests : ApiTestBase
{
    [Fact]
    public async Task Acesso_SemToken_Retorna401()
    {
        var response = await Client.GetAsync("/api/consultas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("autenticado", await ReadErrorAsync(response), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Acesso_ComTokenInvalido_Retorna401ERegistraAuditoria()
    {
        var response = await GetAsync("/api/consultas", "token-invalido");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        // A tentativa deve aparecer na auditoria do administrador.
        var tokenAdmin = await LoginAsync(TestData.EmailAdmin, TestData.SenhaAdmin);
        var auditoria = await ReadJsonAsync(await GetAsync("/api/auditoria", tokenAdmin));
        Assert.True(auditoria.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Medico_ListaApenasAsPropriasConsultas()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync("/api/consultas", tokenMedico1);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        foreach (var consulta in json.EnumerateArray())
        {
            Assert.Equal(TestData.IdMedico, consulta.GetProperty("idMedico").GetString());
        }
    }

    [Fact]
    public async Task Medico_NaoAcessaConsultaDeOutroMedico_Retorna403ERegistraAuditoria()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync($"/api/consultas/{TestData.IdConsultaMedico2}", tokenMedico1);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Acesso negado", await ReadErrorAsync(response));

        // Tentativa negada registrada em auditoria.
        var tokenAdmin = await LoginAsync(TestData.EmailAdmin, TestData.SenhaAdmin);
        var auditoria = await ReadJsonAsync(await GetAsync("/api/auditoria", tokenAdmin));
        var negadas = auditoria.EnumerateArray()
            .Where(r => r.TryGetProperty("resultado", out var res) && res.GetString() == "negado")
            .ToList();
        Assert.NotEmpty(negadas);
        Assert.Contains(negadas, r =>
            r.TryGetProperty("recurso", out var recurso) && recurso.GetString() == "consultas" &&
            r.TryGetProperty("acao", out var acao) && acao.GetString() == "ver_consulta");
    }

    [Fact]
    public async Task Medico_AcessaConsultaPropria_Retorna200()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync($"/api/consultas/{TestData.IdConsultaMedico1}", tokenMedico1);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(TestData.IdMedico, json.GetProperty("idMedico").GetString());
    }

    [Fact]
    public async Task Medico_NaoAcessaProntuarioDePacienteSemVinculo_Retorna403()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync($"/api/pacientes/{TestData.IdPaciente2}", tokenMedico1);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Acesso negado", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Medico_AcessaProntuarioDoProprioPaciente_Retorna200()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync($"/api/pacientes/{TestData.IdPaciente}", tokenMedico1);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(TestData.IdPaciente, json.GetProperty("idUsuario").GetString());
    }

    [Fact]
    public async Task Medico_NaoAcessaHistoricoDePacienteSemVinculo_Retorna403()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync($"/api/pacientes/{TestData.IdPaciente2}/historico", tokenMedico1);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Medico_AcessaHistoricoDoProprioPaciente_Retorna200()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync($"/api/pacientes/{TestData.IdPaciente}/historico", tokenMedico1);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.True(json.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Medico_ListaPacientesApenasComVinculoDeAtendimento()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync("/api/pacientes", tokenMedico1);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        foreach (var paciente in json.EnumerateArray())
        {
            Assert.Equal(TestData.IdPaciente, paciente.GetProperty("idUsuario").GetString());
        }
    }

    [Fact]
    public async Task Paciente_ListaApenasAsPropriasConsultas()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await GetAsync("/api/consultas", tokenPaciente);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        foreach (var consulta in json.EnumerateArray())
        {
            Assert.Equal(TestData.IdPaciente, consulta.GetProperty("idPaciente").GetString());
        }
    }

    [Fact]
    public async Task Paciente_NaoAcessaProntuarioDeOutroPaciente_Retorna403()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await GetAsync($"/api/pacientes/{TestData.IdPaciente2}", tokenPaciente);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Acesso negado", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Medico_NaoCancelaConsultaDeOutroMedico_Retorna403()
    {
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await PostAsync($"/api/consultas/{TestData.IdConsultaMedico2}/cancelar", tokenMedico1);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Acesso negado", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Paciente_NaoConcluiConsulta_Retorna403()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await PostAsync($"/api/consultas/{TestData.IdConsultaMedico1}/concluir", tokenPaciente);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Auditoria_MedicoVeApenasOsPropriosRegistros()
    {
        // Gera uma tentativa negada do médico 1 e uma do médico 2.
        var tokenMedico1 = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        await GetAsync($"/api/consultas/{TestData.IdConsultaMedico2}", tokenMedico1);
        var tokenMedico2 = await LoginAsync(TestData.EmailMedico2, TestData.Senha);
        await GetAsync($"/api/consultas/{TestData.IdConsultaMedico1}", tokenMedico2);

        var auditoriaMedico1 = await ReadJsonAsync(await GetAsync("/api/auditoria", tokenMedico1));
        foreach (var registro in auditoriaMedico1.EnumerateArray())
        {
            if (registro.TryGetProperty("idUsuario", out var id) && id.ValueKind == System.Text.Json.JsonValueKind.String)
                Assert.Equal(TestData.IdMedico, id.GetString());
        }
    }

    [Fact]
    public async Task Auditoria_PacienteNaoAcessa_Retorna403()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await GetAsync("/api/auditoria", tokenPaciente);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ExportarDados_RetornaDadosDoProprioTitular()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await GetAsync("/api/lgpd/exportar", tokenPaciente);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(TestData.IdPaciente, json.GetProperty("usuario").GetProperty("idUsuario").GetString());
    }

    [Fact]
    public async Task AnonimizarDados_DesativaContaEImpedeNovoLogin()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await PostAsync("/api/lgpd/anonimizar", tokenPaciente);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // A conta anonimizada não pode mais autenticar.
        var login = await PostJsonAsync("/api/auth/login", new { email = TestData.EmailPaciente, senha = TestData.Senha });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }
}

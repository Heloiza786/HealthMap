using System.Net;
using System.Text.Json;
using Xunit;

namespace HealthMap.Api.Tests;

public class ConsultaApiTests : ApiTestBase
{
    private object AgendarRequest(DateTime dataHora) => new
    {
        idPaciente = TestData.IdPaciente,
        idMedico = TestData.IdMedico,
        dataHora,
        queixaPrincipal = "Dor",
        idUsuarioSolicitante = TestData.IdPaciente,
    };

    [Fact]
    public async Task Post_Agendar_Valido_Retorna201ComStatusPendente()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("pendente", json.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("idConsulta").GetString()));
    }

    [Fact]
    public async Task Post_Agendar_SemAutenticacao_Retorna401()
    {
        var response = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_Agendar_PacienteInexistente_Retorna422()
    {
        var token = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var body = new
        {
            idPaciente = "nao-existe",
            idMedico = TestData.IdMedico,
            dataHora = ProximaSegunda(10),
            queixaPrincipal = "",
            idUsuarioSolicitante = TestData.IdMedico,
        };

        var response = await PostJsonAsync("/api/consultas/agendar", body, token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Paciente não encontrado.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Agendar_MedicoInexistente_Retorna422()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var body = new
        {
            idPaciente = TestData.IdPaciente,
            idMedico = "nao-existe",
            dataHora = ProximaSegunda(10),
            queixaPrincipal = "",
            idUsuarioSolicitante = TestData.IdPaciente,
        };

        var response = await PostJsonAsync("/api/consultas/agendar", body, token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Médico não encontrado.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Agendar_DataPassada_Retorna422()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(DateTime.Now.AddHours(-2)), token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("A data/hora da consulta deve ser futura.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Agendar_ForaDaDisponibilidade_Retorna422()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(19)), token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("O horário selecionado está fora da disponibilidade do médico.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Agendar_EmDiaSemDisponibilidade_Retorna422()
    {
        // Terça-feira não tem disponibilidade cadastrada no seed.
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var terca = ProximaSegunda(10).AddDays(1);
        var response = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(terca), token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("O horário selecionado está fora da disponibilidade do médico.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Agendar_ComConflito_Retorna422()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), token);

        var response = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10).AddMinutes(15)), token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("Já existe uma consulta", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Agendar_ParaOutroPaciente_ComoPaciente_Retorna403()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var body = new
        {
            idPaciente = TestData.IdPaciente2,
            idMedico = TestData.IdMedico,
            dataHora = ProximaSegunda(10),
            queixaPrincipal = "",
            idUsuarioSolicitante = TestData.IdPaciente,
        };

        var response = await PostJsonAsync("/api/consultas/agendar", body, token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Acesso negado", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Get_ConsultaPorId_Existente_Retorna200()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), token);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;

        var response = await GetAsync($"/api/consultas/{id}", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(id, json.GetProperty("idConsulta").GetString());
    }

    [Fact]
    public async Task Get_ConsultaPorId_Inexistente_Retorna404()
    {
        var token = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await GetAsync("/api/consultas/nao-existe", token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Consulta não encontrada.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Cancelar_DefineStatusCancelada()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), tokenPaciente);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;

        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await PostAsync($"/api/consultas/{id}/cancelar", tokenMedico);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var consulta = await ReadJsonAsync(await GetAsync($"/api/consultas/{id}", tokenMedico));
        Assert.Equal("cancelada", consulta.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Post_Cancelar_Inexistente_Retorna422()
    {
        var token = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await PostAsync("/api/consultas/nao-existe/cancelar", token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Consulta não encontrada.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Concluir_DefineStatusConcluida()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), tokenPaciente);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;

        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await PostAsync($"/api/consultas/{id}/concluir", tokenMedico);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var consulta = await ReadJsonAsync(await GetAsync($"/api/consultas/{id}", tokenMedico));
        Assert.Equal("concluida", consulta.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Post_Cancelar_ConsultaConcluida_Retorna422()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), tokenPaciente);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;
        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        await PostAsync($"/api/consultas/{id}/concluir", tokenMedico);

        var response = await PostAsync($"/api/consultas/{id}/cancelar", tokenMedico);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Não é possível cancelar uma consulta já concluída.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Concluir_ConsultaCancelada_Retorna422()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), tokenPaciente);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;
        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        await PostAsync($"/api/consultas/{id}/cancelar", tokenMedico);

        var response = await PostAsync($"/api/consultas/{id}/concluir", tokenMedico);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Não é possível concluir uma consulta cancelada.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Reagendar_Valido_Retorna204EAtualizaStatus()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), tokenPaciente);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;

        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await PostJsonAsync($"/api/consultas/{id}/reagendar", new { dataHora = ProximaSegunda(14) }, tokenMedico);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var consulta = await ReadJsonAsync(await GetAsync($"/api/consultas/{id}", tokenMedico));
        Assert.Equal("reagendada", consulta.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Post_Reagendar_ConsultaConcluida_Retorna422()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), tokenPaciente);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;
        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        await PostAsync($"/api/consultas/{id}/concluir", tokenMedico);

        var response = await PostJsonAsync($"/api/consultas/{id}/reagendar", new { dataHora = ProximaSegunda(14) }, tokenMedico);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Não é possível reagendar uma consulta já concluída.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Reagendar_ComConflito_Retorna422()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(10)), tokenPaciente);
        var jsonCriada = await ReadJsonAsync(criada);
        var id = jsonCriada.GetProperty("idConsulta").GetString()!;
        await PostJsonAsync("/api/consultas/agendar", AgendarRequest(ProximaSegunda(11)), tokenPaciente);

        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await PostJsonAsync($"/api/consultas/{id}/reagendar", new { dataHora = ProximaSegunda(11).AddMinutes(5) }, tokenMedico);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("Já existe uma consulta", await ReadErrorAsync(response));
    }
}

public class FeedbackApiTests : ApiTestBase
{
    private async Task<string> CriarConsultaConcluida()
    {
        var tokenPaciente = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var criada = await PostJsonAsync("/api/consultas/agendar", new
        {
            idPaciente = TestData.IdPaciente,
            idMedico = TestData.IdMedico,
            dataHora = ProximaSegunda(10),
            queixaPrincipal = "",
            idUsuarioSolicitante = TestData.IdPaciente,
        }, tokenPaciente);
        var json = await ReadJsonAsync(criada);
        var id = json.GetProperty("idConsulta").GetString()!;
        var tokenMedico = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        await PostAsync($"/api/consultas/{id}/concluir", tokenMedico);
        return id;
    }

    [Fact]
    public async Task Post_Feedback_Valido_Retorna201()
    {
        var idConsulta = await CriarConsultaConcluida();
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);

        var response = await PostJsonAsync("/api/feedback", new { idConsulta, notaAtendimento = 5, comentario = "Ótimo" }, token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(5, json.GetProperty("notaAtendimento").GetInt32());
    }

    [Fact]
    public async Task Post_Feedback_ConsultaInexistente_Retorna422()
    {
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        var response = await PostJsonAsync("/api/feedback", new { idConsulta = "nao-existe", notaAtendimento = 5, comentario = "" }, token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Consulta não encontrada.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Feedback_NotaInvalida_Retorna400()
    {
        var idConsulta = await CriarConsultaConcluida();
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);

        var response = await PostJsonAsync("/api/feedback", new { idConsulta, notaAtendimento = 6, comentario = "" }, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("nota", await ReadErrorAsync(response), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Post_Feedback_Duplicado_Retorna422()
    {
        var idConsulta = await CriarConsultaConcluida();
        var token = await LoginAsync(TestData.EmailPaciente, TestData.Senha);
        await PostJsonAsync("/api/feedback", new { idConsulta, notaAtendimento = 5, comentario = "Primeiro" }, token);

        var response = await PostJsonAsync("/api/feedback", new { idConsulta, notaAtendimento = 4, comentario = "Segundo" }, token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Esta consulta já possui feedback registrado.", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Post_Feedback_ConsultaDeOutroPaciente_Retorna403()
    {
        // Usuário "usr-2" (médico) não pode avaliar consulta de paciente.
        var token = await LoginAsync(TestData.EmailMedico, TestData.Senha);
        var response = await PostJsonAsync("/api/feedback", new { idConsulta = TestData.IdConsultaMedico1, notaAtendimento = 5, comentario = "" }, token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Acesso negado", await ReadErrorAsync(response));
    }
}

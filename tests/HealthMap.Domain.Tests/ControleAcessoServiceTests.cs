using HealthMap.Domain.Entities;
using HealthMap.Domain.Services;
using HealthMap.Domain.Tests.Fakes;
using Xunit;

namespace HealthMap.Domain.Tests;

/// <summary>
/// Aula 11 — Regras de controle de acesso por perfil no domínio:
/// isolamento entre médicos e vínculo de atendimento para prontuários.
/// </summary>
public class ControleAcessoServiceTests
{
    private static ControleAcessoService CriarServico(
        out InMemoryConsultaRepository consultas,
        InMemoryMedicoRepository? medicos = null,
        InMemoryPacienteRepository? pacientes = null,
        InMemoryAdministradorRepository? administradores = null,
        InMemorySecretariaRepository? secretarias = null)
    {
        consultas = new InMemoryConsultaRepository();
        var servico = new ControleAcessoService(
            administradores ?? new InMemoryAdministradorRepository(),
            medicos ?? new InMemoryMedicoRepository(),
            pacientes ?? new InMemoryPacienteRepository(),
            secretarias ?? new InMemorySecretariaRepository(),
            consultas);
        return servico;
    }

    private static Usuario Medico(string id = "med-1") => new() { IdUsuario = id, Nome = "Médico", Email = $"{id}@x.com" };
    private static Usuario Paciente(string id = "pac-1") => new() { IdUsuario = id, Nome = "Paciente", Email = $"{id}@x.com" };

    [Fact]
    public void TipoDoUsuario_IdentificaPerfisCorretamente()
    {
        var servico = CriarServico(out _,
            medicos: new InMemoryMedicoRepository(new Medico { IdUsuario = "med-1", Crm = "1", IdEspecialidade = "e" }),
            pacientes: new InMemoryPacienteRepository(new Paciente { IdUsuario = "pac-1" }),
            administradores: new InMemoryAdministradorRepository(new Administrador { IdUsuario = "adm-1" }),
            secretarias: new InMemorySecretariaRepository(new Secretaria { IdUsuario = "sec-1" }));

        Assert.Equal(TiposUsuario.Admin, servico.TipoDoUsuario(Medico("adm-1")));
        Assert.Equal(TiposUsuario.Medico, servico.TipoDoUsuario(Medico("med-1")));
        Assert.Equal(TiposUsuario.Paciente, servico.TipoDoUsuario(Paciente("pac-1")));
        Assert.Equal(TiposUsuario.Secretaria, servico.TipoDoUsuario(Medico("sec-1")));
    }

    [Fact]
    public void Medico_VeApenasConsultasProprias()
    {
        var servico = CriarServico(out var consultas,
            medicos: new InMemoryMedicoRepository(
                new Medico { IdUsuario = "med-1", Crm = "1", IdEspecialidade = "e" },
                new Medico { IdUsuario = "med-2", Crm = "2", IdEspecialidade = "e" }));
        consultas.Add(new Consulta { IdConsulta = "c1", IdMedico = "med-1", IdPaciente = "pac-1" });
        consultas.Add(new Consulta { IdConsulta = "c2", IdMedico = "med-2", IdPaciente = "pac-2" });

        var visiveis = servico.FiltrarConsultas(Medico("med-1"), consultas.GetAll()).ToList();

        Assert.Single(visiveis);
        Assert.Equal("c1", visiveis[0].IdConsulta);
    }

    [Fact]
    public void Medico_NaoPodeVerConsultaDeOutroMedico()
    {
        var servico = CriarServico(out var consultas,
            medicos: new InMemoryMedicoRepository(
                new Medico { IdUsuario = "med-1", Crm = "1", IdEspecialidade = "e" },
                new Medico { IdUsuario = "med-2", Crm = "2", IdEspecialidade = "e" }));
        var consultaDeOutro = new Consulta { IdConsulta = "c2", IdMedico = "med-2", IdPaciente = "pac-2" };
        consultas.Add(consultaDeOutro);

        Assert.False(servico.PodeVerConsulta(Medico("med-1"), consultaDeOutro));
        Assert.False(servico.PodeAlterarConsulta(Medico("med-1"), consultaDeOutro));
    }

    [Fact]
    public void Medico_PodeVerEAlterarConsultaPropria()
    {
        var servico = CriarServico(out var consultas,
            medicos: new InMemoryMedicoRepository(new Medico { IdUsuario = "med-1", Crm = "1", IdEspecialidade = "e" }));
        var consultaPropria = new Consulta { IdConsulta = "c1", IdMedico = "med-1", IdPaciente = "pac-1" };
        consultas.Add(consultaPropria);

        Assert.True(servico.PodeVerConsulta(Medico("med-1"), consultaPropria));
        Assert.True(servico.PodeAlterarConsulta(Medico("med-1"), consultaPropria));
    }

    [Fact]
    public void Medico_AcessaProntuarioSomenteComVinculoDeAtendimento()
    {
        var servico = CriarServico(out var consultas,
            medicos: new InMemoryMedicoRepository(new Medico { IdUsuario = "med-1", Crm = "1", IdEspecialidade = "e" }),
            pacientes: new InMemoryPacienteRepository(
                new Paciente { IdUsuario = "pac-1" },
                new Paciente { IdUsuario = "pac-2" }));
        consultas.Add(new Consulta { IdConsulta = "c1", IdMedico = "med-1", IdPaciente = "pac-1" });

        Assert.True(servico.PodeVerPaciente(Medico("med-1"), "pac-1"));
        Assert.False(servico.PodeVerPaciente(Medico("med-1"), "pac-2"));
    }

    [Fact]
    public void Paciente_VeApenasConsultasEProntuarioProprios()
    {
        var servico = CriarServico(out var consultas,
            pacientes: new InMemoryPacienteRepository(
                new Paciente { IdUsuario = "pac-1" },
                new Paciente { IdUsuario = "pac-2" }));
        consultas.Add(new Consulta { IdConsulta = "c1", IdMedico = "med-1", IdPaciente = "pac-1" });
        consultas.Add(new Consulta { IdConsulta = "c2", IdMedico = "med-2", IdPaciente = "pac-2" });

        var visiveis = servico.FiltrarConsultas(Paciente("pac-1"), consultas.GetAll()).ToList();

        Assert.Single(visiveis);
        Assert.Equal("c1", visiveis[0].IdConsulta);
        Assert.True(servico.PodeVerPaciente(Paciente("pac-1"), "pac-1"));
        Assert.False(servico.PodeVerPaciente(Paciente("pac-1"), "pac-2"));
    }

    [Fact]
    public void Admin_EnxergaTodasAsConsultasEPacientes()
    {
        var servico = CriarServico(out var consultas,
            medicos: new InMemoryMedicoRepository(new Medico { IdUsuario = "med-1", Crm = "1", IdEspecialidade = "e" }),
            pacientes: new InMemoryPacienteRepository(
                new Paciente { IdUsuario = "pac-1" },
                new Paciente { IdUsuario = "pac-2" }),
            administradores: new InMemoryAdministradorRepository(new Administrador { IdUsuario = "adm-1" }));
        consultas.Add(new Consulta { IdConsulta = "c1", IdMedico = "med-1", IdPaciente = "pac-1" });
        consultas.Add(new Consulta { IdConsulta = "c2", IdMedico = "med-1", IdPaciente = "pac-2" });

        var admin = Medico("adm-1");

        Assert.Equal(2, servico.FiltrarConsultas(admin, consultas.GetAll()).Count());
        Assert.True(servico.PodeVerPaciente(admin, "pac-1"));
        Assert.True(servico.PodeVerPaciente(admin, "pac-2"));
    }

    [Fact]
    public void Paciente_NaoPodeAgendarParaOutraPessoa()
    {
        var servico = CriarServico(out _,
            pacientes: new InMemoryPacienteRepository(new Paciente { IdUsuario = "pac-1" }));

        Assert.True(servico.PodeAgendarParaPaciente(Paciente("pac-1"), "pac-1"));
        Assert.False(servico.PodeAgendarParaPaciente(Paciente("pac-1"), "pac-2"));
    }
}

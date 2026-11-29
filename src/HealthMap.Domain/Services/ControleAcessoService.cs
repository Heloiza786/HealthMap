using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;

namespace HealthMap.Domain.Services;

public static class TiposUsuario
{
    public const string Admin = "admin";
    public const string Medico = "medico";
    public const string Paciente = "paciente";
    public const string Secretaria = "secretaria";
}

/// <summary>
/// Regras de acesso por perfil (Aula 11). As verificações acontecem no
/// backend, em toda leitura/escrita de consultas e prontuários, para que
/// um médico acesse somente os dados dos pacientes sob sua responsabilidade,
/// independentemente de restrições na interface.
/// </summary>
public class ControleAcessoService
{
    private readonly IAdministradorRepository _administradores;
    private readonly IMedicoRepository _medicos;
    private readonly IPacienteRepository _pacientes;
    private readonly ISecretariaRepository _secretarias;
    private readonly IConsultaRepository _consultas;

    public ControleAcessoService(
        IAdministradorRepository administradores,
        IMedicoRepository medicos,
        IPacienteRepository pacientes,
        ISecretariaRepository secretarias,
        IConsultaRepository consultas)
    {
        _administradores = administradores;
        _medicos = medicos;
        _pacientes = pacientes;
        _secretarias = secretarias;
        _consultas = consultas;
    }

    public string TipoDoUsuario(Usuario usuario)
    {
        if (_administradores.GetById(usuario.IdUsuario) is not null) return TiposUsuario.Admin;
        if (_medicos.GetById(usuario.IdUsuario) is not null) return TiposUsuario.Medico;
        if (_pacientes.GetById(usuario.IdUsuario) is not null) return TiposUsuario.Paciente;
        if (_secretarias.GetById(usuario.IdUsuario) is not null) return TiposUsuario.Secretaria;
        return string.Empty;
    }

    public bool EhAdmin(Usuario usuario) => TipoDoUsuario(usuario) == TiposUsuario.Admin;
    public bool EhMedico(Usuario usuario) => TipoDoUsuario(usuario) == TiposUsuario.Medico;
    public bool EhPaciente(Usuario usuario) => TipoDoUsuario(usuario) == TiposUsuario.Paciente;

    /// <summary>Médico responsável ou administrador podem alterar a consulta.</summary>
    public bool PodeAlterarConsulta(Usuario usuario, Consulta consulta)
    {
        var tipo = TipoDoUsuario(usuario);
        return tipo switch
        {
            TiposUsuario.Admin => true,
            TiposUsuario.Medico => consulta.IdMedico == usuario.IdUsuario,
            _ => false,
        };
    }

    /// <summary>
    /// Leitura de consulta: médico responsável, o próprio paciente,
    /// secretária (apoio administrativo) ou administrador.
    /// </summary>
    public bool PodeVerConsulta(Usuario usuario, Consulta consulta)
    {
        var tipo = TipoDoUsuario(usuario);
        return tipo switch
        {
            TiposUsuario.Admin or TiposUsuario.Secretaria => true,
            TiposUsuario.Medico => consulta.IdMedico == usuario.IdUsuario,
            TiposUsuario.Paciente => consulta.IdPaciente == usuario.IdUsuario,
            _ => false,
        };
    }

    /// <summary>
    /// Acesso a prontuário/registro do paciente: médico somente se houver
    /// vínculo de atendimento (consulta) com aquele paciente.
    /// </summary>
    public bool PodeVerPaciente(Usuario usuario, string idPaciente)
    {
        var tipo = TipoDoUsuario(usuario);
        return tipo switch
        {
            TiposUsuario.Admin or TiposUsuario.Secretaria => true,
            TiposUsuario.Paciente => usuario.IdUsuario == idPaciente,
            TiposUsuario.Medico => _consultas.GetByMedico(usuario.IdUsuario)
                .Any(c => c.IdPaciente == idPaciente),
            _ => false,
        };
    }

    /// <summary>Filtra a listagem de consultas conforme o perfil do usuário.</summary>
    public IEnumerable<Consulta> FiltrarConsultas(Usuario usuario, IEnumerable<Consulta> todas)
    {
        var tipo = TipoDoUsuario(usuario);
        return tipo switch
        {
            TiposUsuario.Admin or TiposUsuario.Secretaria => todas,
            TiposUsuario.Medico => todas.Where(c => c.IdMedico == usuario.IdUsuario),
            TiposUsuario.Paciente => todas.Where(c => c.IdPaciente == usuario.IdUsuario),
            _ => Enumerable.Empty<Consulta>(),
        };
    }

    /// <summary>
    /// Listagem de pacientes: médico enxerga apenas pacientes com vínculo de
    /// atendimento; paciente enxerga apenas a si mesmo.
    /// </summary>
    public IEnumerable<Paciente> FiltrarPacientes(Usuario usuario, IEnumerable<Paciente> todos)
    {
        var tipo = TipoDoUsuario(usuario);
        return tipo switch
        {
            TiposUsuario.Admin or TiposUsuario.Secretaria => todos,
            TiposUsuario.Paciente => todos.Where(p => p.IdUsuario == usuario.IdUsuario),
            TiposUsuario.Medico => todos.Where(p => _consultas.GetByMedico(usuario.IdUsuario)
                .Any(c => c.IdPaciente == p.IdUsuario)),
            _ => Enumerable.Empty<Paciente>(),
        };
    }

    /// <summary>
    /// Paciente só pode agendar consulta para si mesmo; médicos/secretária/admin
    /// podem agendar para qualquer paciente.
    /// </summary>
    public bool PodeAgendarParaPaciente(Usuario usuario, string idPaciente)
    {
        var tipo = TipoDoUsuario(usuario);
        return tipo switch
        {
            TiposUsuario.Paciente => usuario.IdUsuario == idPaciente,
            TiposUsuario.Admin or TiposUsuario.Secretaria or TiposUsuario.Medico => true,
            _ => false,
        };
    }
}

using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;

namespace HealthMap.Domain.Services;

/// <summary>
/// Registra tentativas de acesso relevantes (Aula 11) e alimenta o
/// log de auditoria revisado na adequação à LGPD (Aula 12).
/// </summary>
public class AuditoriaService
{
    private readonly IRegistroAuditoriaRepository _registros;
    private readonly TimeProvider _clock;

    public AuditoriaService(IRegistroAuditoriaRepository registros, TimeProvider clock)
    {
        _registros = registros;
        _clock = clock;
    }

    public void Registrar(
        Usuario? usuario,
        string? tipoUsuario,
        string acao,
        string recurso,
        string? idRecurso,
        bool permitido,
        string motivo,
        string? ipOrigem)
    {
        _registros.Add(new RegistroAuditoria
        {
            IdUsuario = usuario?.IdUsuario,
            TipoUsuario = tipoUsuario,
            Acao = acao,
            Recurso = recurso,
            IdRecurso = idRecurso,
            Resultado = permitido ? "permitido" : "negado",
            Motivo = motivo,
            IpOrigem = ipOrigem,
            DataHora = _clock.GetUtcNow().UtcDateTime,
        });
    }

    public void RegistrarNegado(Usuario? usuario, string? tipoUsuario, string acao, string recurso, string? idRecurso, string motivo, string? ipOrigem) =>
        Registrar(usuario, tipoUsuario, acao, recurso, idRecurso, permitido: false, motivo, ipOrigem);

    public void RegistrarPermitido(Usuario? usuario, string? tipoUsuario, string acao, string recurso, string? idRecurso, string motivo, string? ipOrigem) =>
        Registrar(usuario, tipoUsuario, acao, recurso, idRecurso, permitido: true, motivo, ipOrigem);
}

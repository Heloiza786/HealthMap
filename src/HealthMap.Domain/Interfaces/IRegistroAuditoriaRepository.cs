using HealthMap.Domain.Entities;

namespace HealthMap.Domain.Interfaces;

public interface IRegistroAuditoriaRepository
{
    RegistroAuditoria Add(RegistroAuditoria registro);
    IEnumerable<RegistroAuditoria> GetAll();
    IEnumerable<RegistroAuditoria> GetByUsuario(string idUsuario);
    RegistroAuditoria? GetById(string id);
    int DeleteOlderThan(DateTime limite);
}

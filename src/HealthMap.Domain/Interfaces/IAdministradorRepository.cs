using HealthMap.Domain.Entities;

namespace HealthMap.Domain.Interfaces;

public interface IAdministradorRepository
{
    Administrador? GetById(string idUsuario);
    Administrador Add(Administrador administrador);
    void Delete(string idUsuario);
}

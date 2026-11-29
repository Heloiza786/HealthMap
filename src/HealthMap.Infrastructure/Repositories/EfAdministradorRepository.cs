using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;
using HealthMap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HealthMap.Infrastructure.Repositories;

public class EfAdministradorRepository : IAdministradorRepository
{
    private readonly AppDbContext _db;

    public EfAdministradorRepository(AppDbContext db) => _db = db;

    public Administrador? GetById(string idUsuario) =>
        _db.Administradores.AsNoTracking().FirstOrDefault(a => a.IdUsuario == idUsuario);

    public Administrador Add(Administrador administrador)
    {
        _db.Administradores.Add(administrador);
        _db.SaveChanges();
        return administrador;
    }

    public void Delete(string idUsuario)
    {
        var admin = _db.Administradores.Find(idUsuario);
        if (admin is not null)
        {
            _db.Administradores.Remove(admin);
            _db.SaveChanges();
        }
    }
}

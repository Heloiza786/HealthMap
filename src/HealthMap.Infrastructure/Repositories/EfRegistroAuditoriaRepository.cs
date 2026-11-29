using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;
using HealthMap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HealthMap.Infrastructure.Repositories;

public class EfRegistroAuditoriaRepository : IRegistroAuditoriaRepository
{
    private readonly AppDbContext _db;

    public EfRegistroAuditoriaRepository(AppDbContext db) => _db = db;

    public RegistroAuditoria Add(RegistroAuditoria registro)
    {
        _db.RegistrosAuditoria.Add(registro);
        _db.SaveChanges();
        return registro;
    }

    public IEnumerable<RegistroAuditoria> GetAll() =>
        _db.RegistrosAuditoria.AsNoTracking()
            .OrderByDescending(r => r.DataHora)
            .ToList();

    public IEnumerable<RegistroAuditoria> GetByUsuario(string idUsuario) =>
        _db.RegistrosAuditoria.AsNoTracking()
            .Where(r => r.IdUsuario == idUsuario)
            .OrderByDescending(r => r.DataHora)
            .ToList();

    public RegistroAuditoria? GetById(string id) =>
        _db.RegistrosAuditoria.AsNoTracking().FirstOrDefault(r => r.IdAuditoria == id);

    public int DeleteOlderThan(DateTime limite) =>
        _db.RegistrosAuditoria.Where(r => r.DataHora < limite).ExecuteDelete();
}

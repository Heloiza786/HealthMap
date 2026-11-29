using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;
using HealthMap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HealthMap.Infrastructure.Repositories;

public class EfSessaoRepository : ISessaoRepository
{
    private readonly AppDbContext _db;

    public EfSessaoRepository(AppDbContext db) => _db = db;

    public Sessao Add(Sessao sessao)
    {
        _db.Sessoes.Add(sessao);
        _db.SaveChanges();
        return sessao;
    }

    public Sessao? GetById(string id) =>
        _db.Sessoes.AsNoTracking().FirstOrDefault(s => s.IdSessao == id);

    public Sessao? GetByTokenHash(string tokenHash) =>
        _db.Sessoes.AsNoTracking().FirstOrDefault(s => s.TokenHash == tokenHash);

    public IEnumerable<Sessao> GetAtivasByUsuario(string idUsuario) =>
        _db.Sessoes.AsNoTracking()
            .Where(s => s.IdUsuario == idUsuario && s.RevogadaEm == null)
            .ToList();

    public void Update(Sessao sessao)
    {
        _db.Sessoes.Update(sessao);
        _db.SaveChanges();
    }

    public void RevogarTodasDoUsuario(string idUsuario, DateTime quando)
    {
        _db.Sessoes
            .Where(s => s.IdUsuario == idUsuario && s.RevogadaEm == null)
            .ExecuteUpdate(setters => setters.SetProperty(s => s.RevogadaEm, quando));
    }

    public void Delete(string id)
    {
        var sessao = _db.Sessoes.Find(id);
        if (sessao is not null)
        {
            _db.Sessoes.Remove(sessao);
            _db.SaveChanges();
        }
    }
}

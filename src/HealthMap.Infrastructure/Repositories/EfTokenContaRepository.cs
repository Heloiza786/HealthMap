using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;
using HealthMap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HealthMap.Infrastructure.Repositories;

public class EfTokenContaRepository : ITokenContaRepository
{
    private readonly AppDbContext _db;

    public EfTokenContaRepository(AppDbContext db) => _db = db;

    public TokenConta Add(TokenConta token)
    {
        _db.TokensConta.Add(token);
        _db.SaveChanges();
        return token;
    }

    public TokenConta? GetById(string id) =>
        _db.TokensConta.AsNoTracking().FirstOrDefault(t => t.IdToken == id);

    public TokenConta? GetByTokenHash(string tokenHash) =>
        _db.TokensConta.AsNoTracking().FirstOrDefault(t => t.TokenHash == tokenHash);

    public IEnumerable<TokenConta> GetPendentesByUsuario(string idUsuario, string tipo) =>
        _db.TokensConta.AsNoTracking()
            .Where(t => t.IdUsuario == idUsuario && t.Tipo == tipo && t.UsadoEm == null)
            .ToList();

    public void Update(TokenConta token)
    {
        _db.TokensConta.Update(token);
        _db.SaveChanges();
    }

    public void Delete(string id)
    {
        var token = _db.TokensConta.Find(id);
        if (token is not null)
        {
            _db.TokensConta.Remove(token);
            _db.SaveChanges();
        }
    }
}

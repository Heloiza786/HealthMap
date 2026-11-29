using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;
using HealthMap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HealthMap.Infrastructure.Repositories;

public class EfMensagemEnviadaRepository : IMensagemEnviadaRepository
{
    private readonly AppDbContext _db;

    public EfMensagemEnviadaRepository(AppDbContext db) => _db = db;

    public MensagemEnviada Add(MensagemEnviada mensagem)
    {
        _db.MensagensEnviadas.Add(mensagem);
        _db.SaveChanges();
        return mensagem;
    }

    public IEnumerable<MensagemEnviada> GetAll() =>
        _db.MensagensEnviadas.AsNoTracking()
            .OrderByDescending(m => m.CriadaEm)
            .ToList();

    public void Update(MensagemEnviada mensagem)
    {
        _db.MensagensEnviadas.Update(mensagem);
        _db.SaveChanges();
    }
}

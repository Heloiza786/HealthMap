using HealthMap.Domain.Entities;

namespace HealthMap.Domain.Interfaces;

public interface ISessaoRepository
{
    Sessao Add(Sessao sessao);
    Sessao? GetById(string id);
    Sessao? GetByTokenHash(string tokenHash);
    IEnumerable<Sessao> GetAtivasByUsuario(string idUsuario);
    void Update(Sessao sessao);
    void RevogarTodasDoUsuario(string idUsuario, DateTime quando);
    void Delete(string id);
}

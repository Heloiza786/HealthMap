using HealthMap.Domain.Entities;

namespace HealthMap.Domain.Interfaces;

public interface ITokenContaRepository
{
    TokenConta Add(TokenConta token);
    TokenConta? GetById(string id);
    TokenConta? GetByTokenHash(string tokenHash);
    IEnumerable<TokenConta> GetPendentesByUsuario(string idUsuario, string tipo);
    void Update(TokenConta token);
    void Delete(string id);
}

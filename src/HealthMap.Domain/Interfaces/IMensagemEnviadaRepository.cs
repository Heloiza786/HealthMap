using HealthMap.Domain.Entities;

namespace HealthMap.Domain.Interfaces;

public interface IMensagemEnviadaRepository
{
    MensagemEnviada Add(MensagemEnviada mensagem);
    IEnumerable<MensagemEnviada> GetAll();
    void Update(MensagemEnviada mensagem);
}

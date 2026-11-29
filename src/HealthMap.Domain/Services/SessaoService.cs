using HealthMap.Domain.Entities;
using HealthMap.Domain.Interfaces;

namespace HealthMap.Domain.Services;

/// <summary>
/// Gerencia as sessões de autenticação (Aula 11).
/// O token enviado ao cliente é aleatório; apenas o hash é persistido.
/// </summary>
public class SessaoService
{
    private readonly ISessaoRepository _sessoes;
    private readonly IUsuarioRepository _usuarios;
    private readonly TimeProvider _clock;
    private readonly TimeSpan _duracao;

    public SessaoService(
        ISessaoRepository sessoes,
        IUsuarioRepository usuarios,
        TimeProvider clock,
        TimeSpan duracao)
    {
        _sessoes = sessoes;
        _usuarios = usuarios;
        _clock = clock;
        _duracao = duracao;
    }

    public (bool Sucesso, string? Token, Usuario? Usuario, string? Erro) CriarSessao(string idUsuario)
    {
        var usuario = _usuarios.GetById(idUsuario);
        if (usuario is null || !usuario.Ativo)
            return (false, null, null, "Usuário não encontrado ou inativo.");

        var token = TokenSeguranca.GerarToken();
        var agora = _clock.GetUtcNow().UtcDateTime;

        var sessao = new Sessao
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = TokenSeguranca.Hash(token),
            CriadaEm = agora,
            ExpiraEm = agora.Add(_duracao),
        };
        _sessoes.Add(sessao);

        return (true, token, usuario, null);
    }

    /// <summary>
    /// Valida um token de sessão e devolve o usuário autenticado.
    /// Devolve <c>null</c> para token inválido, expirado ou revogado.
    /// </summary>
    public Usuario? Validar(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var sessao = _sessoes.GetByTokenHash(TokenSeguranca.Hash(token));
        if (sessao is null)
            return null;

        if (sessao.RevogadaEm is not null)
            return null;

        if (sessao.ExpiraEm <= _clock.GetUtcNow().UtcDateTime)
            return null;

        var usuario = _usuarios.GetById(sessao.IdUsuario);
        if (usuario is null || !usuario.Ativo)
            return null;

        return usuario;
    }

    public void Revogar(string token)
    {
        var sessao = _sessoes.GetByTokenHash(TokenSeguranca.Hash(token));
        if (sessao is null || sessao.RevogadaEm is not null) return;

        sessao.RevogadaEm = _clock.GetUtcNow().UtcDateTime;
        _sessoes.Update(sessao);
    }

    public void RevogarTodasDoUsuario(string idUsuario)
    {
        _sessoes.RevogarTodasDoUsuario(idUsuario, _clock.GetUtcNow().UtcDateTime);
    }
}

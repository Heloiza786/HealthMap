namespace HealthMap.Domain.Entities;

/// <summary>
/// Entidade base de usuário do sistema. Cada usuário pode ter, no máximo,
/// um perfil específico (Paciente, Secretaria ou Medico), modelado por uma
/// FK compartilhando o mesmo id_usuario.
/// </summary>
public class Usuario
{
    public string IdUsuario { get; set; } = Guid.NewGuid().ToString();
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty;
    public string Telefone { get; set; } = string.Empty;
    public DateTime? DataNascimento { get; set; }

    /// <summary>Indica que o usuário comprovou controle do e-mail informado (Aula 13).</summary>
    public bool EmailConfirmado { get; set; }

    /// <summary>Consentimento para tratamento de dados pessoais nos termos do aviso de privacidade (Aula 12 — LGPD).</summary>
    public bool ConsentimentoLgpd { get; set; }

    /// <summary>Momento em que o consentimento LGPD foi registrado.</summary>
    public DateTime? ConsentimentoLgpdEm { get; set; }

    /// <summary>Conta ativa (desativada/anonimizada pela LGPD fica <c>false</c>).</summary>
    public bool Ativo { get; set; } = true;

    /// <summary>Data de criação do cadastro.</summary>
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

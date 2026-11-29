using System.ComponentModel.DataAnnotations;

namespace HealthMap.Api.Dtos;

public class LoginRequest
{
    [Required(ErrorMessage = "O campo e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "O campo senha é obrigatório.")]
    public string Senha { get; set; } = string.Empty;
}

public record LoginResponse(string Token, string IdUsuario, string Nome, string Email, string Perfil, bool EmailConfirmado);

public record UsuarioResponse(
    string IdUsuario,
    string Nome,
    string Email,
    string Cpf,
    string Telefone,
    DateTime? DataNascimento,
    bool EmailConfirmado,
    bool ConsentimentoLgpd)
{
    public static UsuarioResponse From(HealthMap.Domain.Entities.Usuario usuario) =>
        new(usuario.IdUsuario, usuario.Nome, usuario.Email, usuario.Cpf, usuario.Telefone,
            usuario.DataNascimento, usuario.EmailConfirmado, usuario.ConsentimentoLgpd);
}

public class ConfirmarEmailRequest
{
    [Required(ErrorMessage = "O token de confirmação é obrigatório.")]
    public string Token { get; set; } = string.Empty;
}

public class ReenviarConfirmacaoRequest
{
    [Required(ErrorMessage = "O campo e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;
}

public class EsqueciSenhaRequest
{
    [Required(ErrorMessage = "O campo e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;
}

public class RedefinirSenhaRequest
{
    [Required(ErrorMessage = "O token de redefinição é obrigatório.")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "O campo nova senha é obrigatório.")]
    public string NovaSenha { get; set; } = string.Empty;

    [Required(ErrorMessage = "A confirmação da nova senha é obrigatória.")]
    public string ConfirmarSenha { get; set; } = string.Empty;
}

public class RegisterPacienteRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")] public string Nome { get; set; } = string.Empty;
    [Required(ErrorMessage = "O campo e-mail é obrigatório."), EmailAddress(ErrorMessage = "E-mail inválido.")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "O campo senha é obrigatório.")] public string Senha { get; set; } = string.Empty;
    [Required(ErrorMessage = "A confirmação de senha é obrigatória.")] public string ConfirmarSenha { get; set; } = string.Empty;
    [Required(ErrorMessage = "O CPF é obrigatório.")] public string Cpf { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public DateTime? DataNascimento { get; set; }
    public string? PlanoSaude { get; set; }
    public string? Endereco { get; set; }
    public bool ConsentimentoLgpd { get; set; }
}

public class RegisterMedicoRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")] public string Nome { get; set; } = string.Empty;
    [Required(ErrorMessage = "O campo e-mail é obrigatório."), EmailAddress(ErrorMessage = "E-mail inválido.")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "O campo senha é obrigatório.")] public string Senha { get; set; } = string.Empty;
    [Required(ErrorMessage = "A confirmação de senha é obrigatória.")] public string ConfirmarSenha { get; set; } = string.Empty;
    [Required(ErrorMessage = "O CPF é obrigatório.")] public string Cpf { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public DateTime? DataNascimento { get; set; }
    [Required(ErrorMessage = "O CRM é obrigatório.")] public string Crm { get; set; } = string.Empty;
    [Required(ErrorMessage = "A especialidade é obrigatória.")] public string Especialidade { get; set; } = string.Empty;
    public bool ConsentimentoLgpd { get; set; }
}

public class RegisterSecretariaRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")] public string Nome { get; set; } = string.Empty;
    [Required(ErrorMessage = "O campo e-mail é obrigatório."), EmailAddress(ErrorMessage = "E-mail inválido.")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "O campo senha é obrigatório.")] public string Senha { get; set; } = string.Empty;
    [Required(ErrorMessage = "A confirmação de senha é obrigatória.")] public string ConfirmarSenha { get; set; } = string.Empty;
    [Required(ErrorMessage = "O CPF é obrigatório.")] public string Cpf { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public DateTime? DataNascimento { get; set; }
    public string? TurnoTrabalho { get; set; }
    public bool ConsentimentoLgpd { get; set; }
}

public class AtualizarUsuarioRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")] public string Nome { get; set; } = string.Empty;
    [Required(ErrorMessage = "O campo e-mail é obrigatório."), EmailAddress(ErrorMessage = "E-mail inválido.")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "O CPF é obrigatório.")] public string Cpf { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public DateTime? DataNascimento { get; set; }
    public string? Senha { get; set; }
    public string? ConfirmarSenha { get; set; }
}

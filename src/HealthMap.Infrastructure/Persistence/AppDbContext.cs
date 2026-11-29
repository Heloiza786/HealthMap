using HealthMap.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HealthMap.Infrastructure.Persistence;

/// <summary>
/// Contexto do Entity Framework Core para persistência em banco SQL.
/// Modela o mesmo domínio que antes era gravado em JSON.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Secretaria> Secretarias => Set<Secretaria>();
    public DbSet<Medico> Medicos => Set<Medico>();
    public DbSet<Especialidade> Especialidades => Set<Especialidade>();
    public DbSet<DisponibilidadeMedico> DisponibilidadesMedico => Set<DisponibilidadeMedico>();
    public DbSet<HistoricoMedico> HistoricosMedicos => Set<HistoricoMedico>();
    public DbSet<Consulta> Consultas => Set<Consulta>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<ConfirmacaoMensagem> ConfirmacoesMensagem => Set<ConfirmacaoMensagem>();
    public DbSet<Administrador> Administradores => Set<Administrador>();
    public DbSet<Sessao> Sessoes => Set<Sessao>();
    public DbSet<TokenConta> TokensConta => Set<TokenConta>();
    public DbSet<RegistroAuditoria> RegistrosAuditoria => Set<RegistroAuditoria>();
    public DbSet<MensagemEnviada> MensagensEnviadas => Set<MensagemEnviada>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ── Usuario ──
        modelBuilder.Entity<Usuario>(e =>
        {
            e.HasKey(u => u.IdUsuario);
            e.Property(u => u.Nome).HasMaxLength(200).IsRequired();
            e.Property(u => u.Email).HasMaxLength(200).IsRequired();
            e.Property(u => u.SenhaHash).HasMaxLength(500).IsRequired();
            e.Property(u => u.Cpf).HasMaxLength(20);
            e.Property(u => u.Telefone).HasMaxLength(30);
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.Cpf).IsUnique();
        });

        // ── Administrador ──
        modelBuilder.Entity<Administrador>(e =>
        {
            e.HasKey(a => a.IdUsuario);
            e.HasOne<Usuario>()
                .WithOne()
                .HasForeignKey<Administrador>(a => a.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Sessão de autenticação (apenas hash do token) ──
        modelBuilder.Entity<Sessao>(e =>
        {
            e.HasKey(s => s.IdSessao);
            e.Property(s => s.IdUsuario).HasMaxLength(50).IsRequired();
            e.Property(s => s.TokenHash).HasMaxLength(200).IsRequired();
            e.HasIndex(s => s.TokenHash).IsUnique();
            e.HasIndex(s => s.IdUsuario);
            e.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(s => s.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Token de conta (confirmação de e-mail / reset de senha) ──
        modelBuilder.Entity<TokenConta>(e =>
        {
            e.HasKey(t => t.IdToken);
            e.Property(t => t.IdUsuario).HasMaxLength(50).IsRequired();
            e.Property(t => t.Tipo).HasMaxLength(30).IsRequired();
            e.Property(t => t.TokenHash).HasMaxLength(200).IsRequired();
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => new { t.IdUsuario, t.Tipo });
            e.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(t => t.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Auditoria de acessos ──
        modelBuilder.Entity<RegistroAuditoria>(e =>
        {
            e.HasKey(r => r.IdAuditoria);
            e.Property(r => r.IdUsuario).HasMaxLength(50);
            e.Property(r => r.TipoUsuario).HasMaxLength(20);
            e.Property(r => r.Acao).HasMaxLength(100).IsRequired();
            e.Property(r => r.Recurso).HasMaxLength(100).IsRequired();
            e.Property(r => r.IdRecurso).HasMaxLength(50);
            e.Property(r => r.Resultado).HasMaxLength(20).IsRequired();
            e.Property(r => r.Motivo).HasMaxLength(500);
            e.Property(r => r.IpOrigem).HasMaxLength(45);
            e.HasIndex(r => r.DataHora);
            e.HasIndex(r => r.IdUsuario);
        });

        // ── Log de mensagens enviadas (e-mails transacionais) ──
        modelBuilder.Entity<MensagemEnviada>(e =>
        {
            e.HasKey(m => m.IdMensagem);
            e.Property(m => m.Destinatario).HasMaxLength(200).IsRequired();
            e.Property(m => m.Tipo).HasMaxLength(40).IsRequired();
            e.Property(m => m.Assunto).HasMaxLength(200);
            e.Property(m => m.Status).HasMaxLength(20).IsRequired();
            e.Property(m => m.Erro).HasMaxLength(500);
        });

        // ── Perfis (FK compartilhando id_usuario) ──
        modelBuilder.Entity<Paciente>(e =>
        {
            e.HasKey(p => p.IdUsuario);
            e.Property(p => p.PlanoSaude).HasMaxLength(100);
            e.Property(p => p.Endereco).HasMaxLength(300);
            e.HasOne<Usuario>()
                .WithOne()
                .HasForeignKey<Paciente>(p => p.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Secretaria>(e =>
        {
            e.HasKey(s => s.IdUsuario);
            e.Property(s => s.TurnoTrabalho).HasMaxLength(50);
            e.HasOne<Usuario>()
                .WithOne()
                .HasForeignKey<Secretaria>(s => s.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Medico>(e =>
        {
            e.HasKey(m => m.IdUsuario);
            e.Property(m => m.Crm).HasMaxLength(30).IsRequired();
            e.Property(m => m.IdEspecialidade).HasMaxLength(50).IsRequired();
            e.HasIndex(m => m.Crm).IsUnique();
            e.HasOne<Usuario>()
                .WithOne()
                .HasForeignKey<Medico>(m => m.IdUsuario)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Especialidade ──
        modelBuilder.Entity<Especialidade>(e =>
        {
            e.HasKey(x => x.IdEspecialidade);
            e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Nome).IsUnique();
        });

        modelBuilder.Entity<Medico>()
            .HasOne<Especialidade>()
            .WithMany()
            .HasForeignKey(m => m.IdEspecialidade)
            .OnDelete(DeleteBehavior.Restrict);

        // ── DisponibilidadeMedico ──
        modelBuilder.Entity<DisponibilidadeMedico>(e =>
        {
            e.HasKey(d => d.IdDisponibilidade);
            e.Property(d => d.IdMedico).HasMaxLength(50).IsRequired();
            e.Property(d => d.HoraInicio).HasMaxLength(5);
            e.Property(d => d.HoraFim).HasMaxLength(5);
            e.HasOne<Medico>()
                .WithMany()
                .HasForeignKey(d => d.IdMedico)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── HistoricoMedico ──
        modelBuilder.Entity<HistoricoMedico>(e =>
        {
            e.HasKey(h => h.IdHistorico);
            e.Property(h => h.IdPaciente).HasMaxLength(50).IsRequired();
            e.Property(h => h.Descricao).HasMaxLength(2000);
            e.HasOne<Paciente>()
                .WithMany()
                .HasForeignKey(h => h.IdPaciente)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Consulta ──
        modelBuilder.Entity<Consulta>(e =>
        {
            e.HasKey(c => c.IdConsulta);
            e.Property(c => c.IdPaciente).HasMaxLength(50).IsRequired();
            e.Property(c => c.IdMedico).HasMaxLength(50).IsRequired();
            e.Property(c => c.Status).HasMaxLength(30).IsRequired();
            e.Property(c => c.QueixaPrincipal).HasMaxLength(2000);
            e.HasOne<Paciente>()
                .WithMany()
                .HasForeignKey(c => c.IdPaciente)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Medico>()
                .WithMany()
                .HasForeignKey(c => c.IdMedico)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Agendamento ──
        modelBuilder.Entity<Agendamento>(e =>
        {
            e.HasKey(a => a.IdAgendamento);
            e.Property(a => a.IdConsulta).HasMaxLength(50).IsRequired();
            e.Property(a => a.IdUsuarioSolicitante).HasMaxLength(50).IsRequired();
            e.HasOne<Consulta>()
                .WithOne()
                .HasForeignKey<Agendamento>(a => a.IdConsulta)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Feedback ──
        modelBuilder.Entity<Feedback>(e =>
        {
            e.HasKey(f => f.IdFeedback);
            e.Property(f => f.IdConsulta).HasMaxLength(50).IsRequired();
            e.Property(f => f.Comentario).HasMaxLength(2000);
            e.HasOne<Consulta>()
                .WithOne()
                .HasForeignKey<Feedback>(f => f.IdConsulta)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── ConfirmacaoMensagem ──
        modelBuilder.Entity<ConfirmacaoMensagem>(e =>
        {
            e.HasKey(m => m.IdMensagem);
            e.Property(m => m.IdConsulta).HasMaxLength(50).IsRequired();
            e.Property(m => m.TipoMensagem).HasMaxLength(50);
            e.Property(m => m.TextoMensagem).HasMaxLength(2000);
            e.Property(m => m.StatusEnvio).HasMaxLength(30);
            e.Property(m => m.RespostaPaciente).HasMaxLength(500);
            e.HasOne<Consulta>()
                .WithMany()
                .HasForeignKey(m => m.IdConsulta)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

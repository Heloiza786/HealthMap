using HealthMap.Domain.Entities;
using HealthMap.Domain.Services;
using HealthMap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HealthMap.Api.Data;

/// <summary>
/// Cria o esquema do banco SQL (SQLite) e garante os dados iniciais de demonstração.
/// Substitui o antigo seed do arquivo JSON, preservando as mesmas credenciais demo
/// e adicionando cenários para o controle de acesso por médico (Aula 11):
/// um segundo médico com paciente próprio e vínculos de atendimento distintos.
/// </summary>
public static class DatabaseSeeder
{
    public static void Initialize(AppDbContext db)
    {
        db.Database.EnsureCreated();

        // Bancos criados por versões anteriores (sem as tabelas de segurança)
        // são recriados para evitar erros de esquema ao iniciar a aplicação.
        try
        {
            db.Database.ExecuteSqlRaw("SELECT COUNT(*) FROM Sessoes");
        }
        catch (Exception)
        {
            db.Database.EnsureDeleted();
            db.Database.EnsureCreated();
        }

        if (db.Usuarios.Any()) return;

        var agora = DateTime.UtcNow;

        // Usuário administrador
        var adminUser = new Usuario
        {
            IdUsuario = "usr-0",
            Nome = "Administrador",
            Email = "admin@healthmap.com",
            SenhaHash = PasswordHasher.Hash("admin123"),
            Cpf = "000.000.000-00",
            Telefone = "(11) 90000-0000",
            DataNascimento = new DateTime(1985, 1, 10),
            EmailConfirmado = true,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = agora,
            CriadoEm = agora,
        };

        // Usuário paciente
        var pacienteUser = new Usuario
        {
            IdUsuario = "usr-1",
            Nome = "Maria Oliveira",
            Email = "paciente@gmail.com",
            SenhaHash = PasswordHasher.Hash("123"),
            Cpf = "123.456.789-00",
            Telefone = "(11) 98888-0001",
            DataNascimento = new DateTime(1990, 5, 12),
            EmailConfirmado = true,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = agora,
            CriadoEm = agora,
        };

        // Usuário médico
        var medicoUser = new Usuario
        {
            IdUsuario = "usr-2",
            Nome = "Dr. Carlos Silva",
            Email = "medico@gmail.com",
            SenhaHash = PasswordHasher.Hash("123"),
            Cpf = "111.222.333-44",
            Telefone = "(11) 99999-0001",
            DataNascimento = new DateTime(1980, 3, 20),
            EmailConfirmado = true,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = agora,
            CriadoEm = agora,
        };

        // Usuário secretária
        var secretariaUser = new Usuario
        {
            IdUsuario = "usr-3",
            Nome = "Secretaria Ana",
            Email = "secretaria@gmail.com",
            SenhaHash = PasswordHasher.Hash("123"),
            Cpf = "555.666.777-88",
            Telefone = "(11) 97777-0001",
            DataNascimento = new DateTime(1995, 7, 1),
            EmailConfirmado = true,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = agora,
            CriadoEm = agora,
        };

        // Segundo médico (cenário de isolamento entre médicos — Aula 11)
        var medico2User = new Usuario
        {
            IdUsuario = "usr-4",
            Nome = "Dra. Ana Costa",
            Email = "ana.costa@healthmap.com",
            SenhaHash = PasswordHasher.Hash("123"),
            Cpf = "222.333.444-55",
            Telefone = "(11) 99999-0002",
            DataNascimento = new DateTime(1982, 9, 15),
            EmailConfirmado = true,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = agora,
            CriadoEm = agora,
        };

        // Segundo paciente (atendido pelo segundo médico)
        var paciente2User = new Usuario
        {
            IdUsuario = "usr-5",
            Nome = "João Santos",
            Email = "joao.santos@healthmap.com",
            SenhaHash = PasswordHasher.Hash("123"),
            Cpf = "987.654.321-00",
            Telefone = "(11) 98888-0002",
            DataNascimento = new DateTime(1992, 2, 25),
            EmailConfirmado = true,
            ConsentimentoLgpd = true,
            ConsentimentoLgpdEm = agora,
            CriadoEm = agora,
        };

        db.Usuarios.AddRange(adminUser, pacienteUser, medicoUser, secretariaUser, medico2User, paciente2User);
        db.Administradores.Add(new Administrador { IdUsuario = "usr-0" });

        var especialidades = new[]
        {
            new Especialidade { IdEspecialidade = "esp-1", Nome = "Ortopedia" },
            new Especialidade { IdEspecialidade = "esp-2", Nome = "Dermatologia" },
            new Especialidade { IdEspecialidade = "esp-3", Nome = "Cardiologia" },
        };
        db.Especialidades.AddRange(especialidades);

        db.Pacientes.Add(new Paciente { IdUsuario = "usr-1", PlanoSaude = "Unimed", Endereco = "Rua A, 123" });
        db.Pacientes.Add(new Paciente { IdUsuario = "usr-5", PlanoSaude = "SulAmérica", Endereco = "Rua B, 456" });
        db.Secretarias.Add(new Secretaria { IdUsuario = "usr-3", TurnoTrabalho = "Manhã" });
        db.Medicos.Add(new Medico { IdUsuario = "usr-2", IdEspecialidade = "esp-1", Crm = "123456-SP" });
        db.Medicos.Add(new Medico { IdUsuario = "usr-4", IdEspecialidade = "esp-2", Crm = "654321-SP" });

        db.DisponibilidadesMedico.AddRange(
            new DisponibilidadeMedico
            {
                IdDisponibilidade = "disp-1",
                IdMedico = "usr-2",
                DiaSemana = 1,
                HoraInicio = "08:00",
                HoraFim = "17:00",
            },
            new DisponibilidadeMedico
            {
                IdDisponibilidade = "disp-2",
                IdMedico = "usr-4",
                DiaSemana = 1,
                HoraInicio = "08:00",
                HoraFim = "17:00",
            });

        // Consultas concluídas no passado, uma para cada vínculo médico/paciente.
        db.Consultas.AddRange(
            new Consulta
            {
                IdConsulta = "cons-1",
                IdPaciente = "usr-1",
                IdMedico = "usr-2",
                DataHora = agora.AddDays(-3),
                Status = "concluida",
                QueixaPrincipal = "Consulta de rotina",
            },
            new Consulta
            {
                IdConsulta = "cons-2",
                IdPaciente = "usr-5",
                IdMedico = "usr-4",
                DataHora = agora.AddDays(-2),
                Status = "concluida",
                QueixaPrincipal = "Avaliação dermatológica",
            });

        db.HistoricosMedicos.AddRange(
            new HistoricoMedico
            {
                IdHistorico = "hist-1",
                IdPaciente = "usr-1",
                Descricao = "Paciente com acompanhamento ortopédico.",
                DataRegistro = agora.AddDays(-3),
            },
            new HistoricoMedico
            {
                IdHistorico = "hist-2",
                IdPaciente = "usr-5",
                Descricao = "Paciente com acompanhamento dermatológico.",
                DataRegistro = agora.AddDays(-2),
            });

        db.SaveChanges();
    }
}

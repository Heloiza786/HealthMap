using HealthMap.Domain.Interfaces;
using HealthMap.Domain.Services;
using HealthMap.Infrastructure.Persistence;
using HealthMap.Infrastructure.Repositories;
using HealthMap.Infrastructure.Services;
using HealthMap.Api.Endpoints;
using HealthMap.Api.Middleware;
using HealthMap.Api.Data;

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ── CORS: origens configuráveis (padrão: frontend local) ──
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    ?? new[] { "http://localhost:5177", "http://localhost:3000", "http://localhost:5500", "http://127.0.0.1:5500" };
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// ── Persistência: banco SQL (SQLite via Entity Framework Core) ──
var connectionString = builder.Configuration.GetConnectionString("HealthMap")
    ?? "Data Source=healthmap.db";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// ── Relógio (testável) e opções de segurança/conta ──
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new ContaOpcoes
{
    TamanhoMinimoSenha = builder.Configuration.GetValue<int>("Seguranca:TamanhoMinimoSenha", 8),
    ExpiracaoConfirmacaoEmail = TimeSpan.FromHours(builder.Configuration.GetValue<double>("Seguranca:ExpiracaoConfirmacaoEmailHoras", 24)),
    ExpiracaoResetSenha = TimeSpan.FromHours(builder.Configuration.GetValue<double>("Seguranca:ExpiracaoResetSenhaHoras", 1)),
    IntervaloMinimoReenvio = TimeSpan.FromSeconds(builder.Configuration.GetValue<double>("Seguranca:IntervaloMinimoReenvioSegundos", 60)),
    BaseUrlConfirmacaoEmail = builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:5177",
    BaseUrlRedefinicaoSenha = builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:5177",
});
builder.Services.AddSingleton(new SessaoDuracao(
    TimeSpan.FromHours(builder.Configuration.GetValue<double>("Seguranca:ExpiracaoSessaoHoras", 12))));

// ── Repositories (EF Core / SQLite) ──
builder.Services.AddScoped<IUsuarioRepository, EfUsuarioRepository>();
builder.Services.AddScoped<IPacienteRepository, EfPacienteRepository>();
builder.Services.AddScoped<IMedicoRepository, EfMedicoRepository>();
builder.Services.AddScoped<ISecretariaRepository, EfSecretariaRepository>();
builder.Services.AddScoped<IEspecialidadeRepository, EfEspecialidadeRepository>();
builder.Services.AddScoped<IConsultaRepository, EfConsultaRepository>();
builder.Services.AddScoped<IAgendamentoRepository, EfAgendamentoRepository>();
builder.Services.AddScoped<IFeedbackRepository, EfFeedbackRepository>();
builder.Services.AddScoped<IConfirmacaoMensagemRepository, EfConfirmacaoMensagemRepository>();
builder.Services.AddScoped<IHistoricoMedicoRepository, EfHistoricoMedicoRepository>();
builder.Services.AddScoped<IDisponibilidadeMedicoRepository, EfDisponibilidadeMedicoRepository>();
builder.Services.AddScoped<IAdministradorRepository, EfAdministradorRepository>();
builder.Services.AddScoped<ISessaoRepository, EfSessaoRepository>();
builder.Services.AddScoped<ITokenContaRepository, EfTokenContaRepository>();
builder.Services.AddScoped<IRegistroAuditoriaRepository, EfRegistroAuditoriaRepository>();
builder.Services.AddScoped<IMensagemEnviadaRepository, EfMensagemEnviadaRepository>();

// ── Serviços de domínio ──
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ConsultaService>();
builder.Services.AddScoped<FeedbackService>();
builder.Services.AddScoped<ContaService>();
builder.Services.AddScoped<ControleAcessoService>();
builder.Services.AddScoped<AuditoriaService>();
builder.Services.AddScoped<SessaoService>(sp => new SessaoService(
    sp.GetRequiredService<ISessaoRepository>(),
    sp.GetRequiredService<IUsuarioRepository>(),
    sp.GetRequiredService<TimeProvider>(),
    sp.GetRequiredService<SessaoDuracao>().Duracao));
builder.Services.AddSingleton<ValidationEndpointFilter>();

// ── E-mail transacional (implementação de demonstração com log) ──
builder.Services.AddScoped<IEmailSender, EmailSenderComLog>();

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<AuthenticationMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", timestamp = DateTime.UtcNow }));

app.MapAuthEndpoints();
app.MapUsuarioEndpoints();
app.MapEspecialidadeEndpoints();
app.MapMedicoEndpoints();
app.MapPacienteEndpoints();
app.MapSecretariaEndpoints();
app.MapConsultaEndpoints();
app.MapFeedbackEndpoints();
app.MapAuditoriaEndpoints();
app.MapLgpdEndpoints();

// ── Inicialização do banco + retenção de logs (LGPD) ──
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DatabaseSeeder.Initialize(db);

    var retencaoDias = builder.Configuration.GetValue<int>("Privacidade:RetencaoAuditoriaDias", 180);
    if (retencaoDias > 0)
    {
        var limite = DateTime.UtcNow.AddDays(-retencaoDias);
        var removidos = scope.ServiceProvider
            .GetRequiredService<IRegistroAuditoriaRepository>()
            .DeleteOlderThan(limite);
        if (removidos > 0)
            app.Logger.LogInformation("LGPD: {Removidos} registros de auditoria antigos foram descartados (retenção de {Dias} dias).", removidos, retencaoDias);
    }
}

app.Run();

/// <summary>Duração das sessões de autenticação (para injeção tipada).</summary>
public sealed record SessaoDuracao(TimeSpan Duracao);

/// <summary>
/// Declaração parcial para permitir que os testes de integração usem
/// <see cref="Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory{TEntryPoint}"/>.
/// </summary>
public partial class Program { }

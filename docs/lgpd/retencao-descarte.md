# LGPD — Retenção, Descarte e Logs

Projeto: **HealthMap (MedCloud)** · Aula 12 — Privacidade e Segurança dos Dados
Última revisão: 29/11/2026

## 1. Tabela de retenção

| Dado | Local | Prazo de retenção | Descarte |
|------|-------|-------------------|----------|
| Cadastro (nome, e-mail, CPF, telefone, nascimento) | SQLite `Usuarios` | Enquanto a conta estiver ativa | Anonimização via `POST /api/lgpd/anonimizar` (nome/e-mail/CPF/telefone/nascimento removidos, conta desativada) |
| Dados profissionais (CRM, especialidade) | SQLite `Medicos` | Enquanto a conta estiver ativa | Exclusão/anonimização junto com o usuário |
| Consultas e histórico médico (prontuário) | SQLite `Consultas`, `HistoricosMedicos` | Prazos legais de guarda de prontuário (definir com assessoria jurídica) | Não descartado automaticamente no ambiente acadêmico |
| Feedback de atendimento | SQLite `Feedbacks` | Enquanto o prontuário for mantido | Junto com a consulta |
| Sessões de autenticação | SQLite `Sessoes` | 12 h (expiração) | Expiram; revogadas no logout, na troca de senha e na anonimização |
| Tokens de confirmação de e-mail | SQLite `TokensConta` | 24 h ou até o uso | Marcados como usados (uso único); expirados são rejeitados |
| Tokens de redefinição de senha | SQLite `TokensConta` | 1 h ou até o uso | Marcados como usados; expirados são rejeitados |
| Registros de auditoria | SQLite `RegistrosAuditoria` | 180 dias (`Privacidade:RetencaoAuditoriaDias`) | Descarte automático na inicialização da API (`DeleteOlderThan`) |
| Log de mensagens de e-mail | SQLite `MensagensEnviadas` | Enquanto durar a auditoria operacional | Descarte manual/administrativo |

## 2. Regras de descarte seguro

- **Tokens e sessões nunca são persistidos em texto claro** — apenas o hash
  SHA-256; mesmo em caso de leitura indevida do banco, não podem ser reutilizados.
- **Anonimização irreversível**: ao exercer o direito de eliminação, o sistema
  substitui os identificadores por `[removido]`, remove CPF/telefone/nascimento,
  gera senha aleatória inutilizável e desativa a conta, além de revogar todas as
  sessões.
- **Descarte de auditoria**: registros com mais de 180 dias são apagados
  automaticamente na inicialização (ver `Program.cs`). O prazo é configurável
  em `appsettings.json`.
- **E-mails transacionais** registram apenas destinatário, tipo, assunto e
  status — sem o corpo completo sensível.

## 3. Logs — o que registramos e por quê

| Evento | Onde | Conteúdo | Finalidade |
|--------|------|----------|------------|
| Login (sucesso/falha) | `RegistrosAuditoria` | usuário, perfil, resultado, IP, horário | Detecção de força bruta e auditoria |
| Acesso a consulta/prontuário (permitido/negado) | `RegistrosAuditoria` | usuário, perfil, recurso, id do recurso, resultado, motivo, IP | Bloqueio e investigação de acessos indevidos (Aula 11) |
| Alterações de consulta (agendar/cancelar/concluir/reagendar) | `RegistrosAuditoria` | idem | Rastreabilidade clínica/operacional |
| E-mail transacional enviado | `MensagensEnviadas` | destinatário, tipo, assunto, status | Suporte e auditoria de comunicações |
| Falha de autenticação por token inválido | `RegistrosAuditoria` | recurso, resultado negado, IP | Detecção de tentativas de reuso/forja de token |

**Não registramos**: senhas (nem hash em log), tokens em texto claro, conteúdo
completo de e-mails nem dados clínicos em logs.

## 4. Backup e recuperação

- O banco SQLite (`healthmap.db`) é gerado em tempo de execução e ignorado no
  git (`.gitignore`). Em produção, adotar backup criptografado e teste de
  restauração periódico.
- Os dados de demonstração (seeder) não contêm dados reais de pacientes.

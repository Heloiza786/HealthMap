# LGPD — Mapeamento de Dados Pessoais e Sensíveis

Projeto: **HealthMap (MedCloud)** · Aula 12 — Privacidade e Segurança dos Dados
Última revisão: 29/11/2026

Este documento identifica os dados pessoais e dados pessoais sensíveis tratados
pelo sistema, as finalidades e bases legais, os fluxos e o ciclo de vida de cada
categoria. Complementa o [Aviso de Privacidade](../../pages/Privacidade/Privacidade.html)
exibido aos usuários e a [Política de Privacidade](politica-privacidade.md).

## 1. Inventário de dados

| # | Categoria | Dados | Natureza | Base legal (LGPD) | Finalidade | Coleta | Fluxo | Retenção |
|---|-----------|-------|----------|-------------------|------------|--------|-------|----------|
| D1 | Identificação do titular | nome, CPF, data de nascimento | Pessoal | Execução de contrato (art. 7º, V); obrigação legal (art. 7º, II) | Criar a conta, identificar o paciente/médico no atendimento | Cadastro (RegisterPac/Med/Sec) | Navegador → API (.NET) → SQLite (`Usuarios`) | Enquanto a conta estiver ativa |
| D2 | Contato | e-mail, telefone | Pessoal | Execução de contrato (art. 7º, V); consentimento (art. 7º, I) para notificações | Autenticação, confirmação de e-mail, redefinição de senha, lembretes de consulta | Cadastro / edição de perfil | Navegador → API → SQLite (`Usuarios`); e-mail transacional | Enquanto a conta estiver ativa; logs de e-mail enquanto durar a auditoria |
| D3 | Identificação profissional | CRM, especialidade | Pessoal | Exercício regular de direitos (art. 7º, VI); execução de contrato | Identificar o médico responsável pelo atendimento | Cadastro médico (RegisterMed) | Navegador → API → SQLite (`Medicos`, `Especialidades`) | Enquanto a conta estiver ativa |
| D4 | Dados de saúde (SENSÍVEIS) | consultas, data/hora, status, queixa principal, histórico médico, feedbacks | Sensível (art. 5º, II) | Proteção da saúde (art. 11, II, "g") | Agendar e realizar atendimento médico; histórico clínico | Agendamento e atendimento | Navegador → API → SQLite (`Consultas`, `HistoricosMedicos`, `Feedbacks`) | Prazos legais de guarda de prontuário |
| D5 | Dados de acesso/segurança | registros de auditoria (usuário, ação, recurso, resultado, IP), sessões (hash), tokens de conta (hash) | Pessoal (IP) / técnicos | Legítimo interesse — segurança (art. 7º, IX); obrigação legal | Detectar e investigar acessos indevidos a prontuários | Automático (middleware/endpoints) | Servidor → SQLite (`RegistrosAuditoria`, `Sessoes`, `TokensConta`) | Auditoria: 180 dias (configurável). Sessões e tokens: expiram e são marcados como usados/revogados |

## 2. Dados sensíveis — tratamento específico (art. 11)

- Os dados de saúde (D4) são tratados **apenas** para a prestação do serviço de
  saúde (agendamento, atendimento e histórico clínico), com base no art. 11, II, "g".
- O acesso é restrito pelo backend ao **médico responsável pelo atendimento**,
  ao próprio paciente e, quando necessário, à secretaria/administrador
  (mínimo privilégio — ver [controle de acesso](../../plans/cronograma.md)).
- Tentativas de acesso de médicos a prontuários de pacientes sem vínculo de
  atendimento são **bloqueadas e registradas** na tabela `RegistrosAuditoria`.

## 3. Fluxos de dados

1. **Cadastro** — dados do formulário → validação no backend (formato/unicidade
   de e-mail, confirmação de senha, consentimento obrigatório) → gravação em
   SQLite com senha em hash PBKDF2 → token de confirmação de e-mail (hash) e
   envio de mensagem transacional (log em `MensagensEnviadas`).
2. **Atendimento** — agendamento de consulta (paciente/médico) → `Consultas` →
   conclusão com histórico em `HistoricosMedicos`.
3. **Segurança** — autenticação por sessão (hash do token), autorização por
   perfil em cada endpoint, auditoria de tentativas permitidas/negadas.
4. **Direitos do titular** — exportação em `GET /api/lgpd/exportar` e
   anonimização/desativação em `POST /api/lgpd/anonimizar`.

## 4. Necessidade e minimização

- Não coletamos dados de saúde além do necessário para o atendimento.
- Não exibimos CPF completo em listagens; respostas de API não expõem `senhaHash`.
- Tokens nunca são persistidos em texto claro (apenas hash SHA-256).
- O campo de consentimento é registrado com data/hora (`ConsentimentoLgpdEm`).

## 5. Compartilhamento

Não há compartilhamento com terceiros. Os dados permanecem no banco SQLite da
aplicação; o e-mail transacional usa apenas o endereço do destinatário.

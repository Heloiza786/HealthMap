# LGPD — Avaliação de Riscos de Privacidade e Segurança

Projeto: **HealthMap (MedCloud)** · Aula 12 — Privacidade e Segurança dos Dados
Última revisão: 29/11/2026

## 1. Ativos e ameaças avaliados

| # | Ativo | Ameaça | Probabilidade | Impacto | Risco | Controle aplicado |
|---|-------|--------|---------------|---------|-------|-------------------|
| R1 | Credenciais de acesso | Senhas armazenadas em texto claro | — | Alto | **Mitigado** | Hash PBKDF2/SHA-256 com salt (`PasswordHasher`) |
| R2 | Sessão de usuário | Token previsível ou reutilizável | Média | Alto | **Mitigado** | Token aleatório (256 bits), expiração de 12 h, hash SHA-256 no banco, revogação no logout e na troca de senha |
| R3 | Prontuário/consulta de paciente | Médico acessa dados de paciente de outro médico | Alta | Alto | **Mitigado** | Autorização no backend por vínculo de atendimento; 403 + registro em `RegistrosAuditoria` (Aula 11) |
| R4 | Registro de tentativas | Acesso indevido sem rastreabilidade | Alta | Médio | **Mitigado** | Auditoria de tentativas permitidas/negadas com usuário, recurso, IP e horário |
| R5 | Conta criada com e-mail de terceiro | Cadastro sem verificação do e-mail | Alta | Médio | **Mitigado** | Token de confirmação de e-mail aleatório, 24 h, uso único; login bloqueado até confirmar (Aula 13) |
| R6 | Redefinição de senha não autorizada | Token de reset reutilizável ou sem expiração | Média | Alto | **Mitigado** | Token aleatório, 1 h, uso único, invalidação após uso e revogação de todas as sessões (Aula 14) |
| R7 | Enumeração de contas | Respostas diferentes para e-mail existente/inexistente | Alta | Baixo | **Mitigado** | Mensagens genéricas em "esqueci minha senha" e reenvio de confirmação |
| R8 | Exposição de dados na API | Listagens públicas de usuários/pacientes/consultas | Alta | Alto | **Mitigado** | Todos os endpoints sensíveis exigem autenticação; listagens filtradas por perfil; `senhaHash` nunca é serializado nas respostas |
| R9 | Vazamento de tokens | Token em texto claro no banco | Média | Alto | **Mitigado** | Apenas hash SHA-256 é persistido (`Sessoes`, `TokensConta`) |
| R10 | Dados obsoletos sem descarte | Acúmulo indefinido de logs com dados pessoais | Média | Médio | **Mitigado** | Retenção de auditoria de 180 dias (`Privacidade:RetencaoAuditoriaDias`) com descarte automático na inicialização |
| R11 | Falta de transparência | Usuário não informado sobre o tratamento | Alta | Médio | **Mitigado** | Aviso de privacidade na página de cadastro (consentimento obrigatório) e página `pages/Privacidade`; exportação e anonimização via `/api/lgpd/*` |
| R12 | Acesso a partir de origens não autorizadas (CORS) | Frontend de qualquer origem consumindo a API | Média | Médio | **Mitigado** | CORS restrito a origens configuradas em `appsettings.json` (`Cors:Origins`) |

## 2. Riscos residuais e tratamento

| Risco residual | Justificativa | Tratamento futuro |
|----------------|---------------|-------------------|
| Banco SQLite sem criptografia em repouso | Ambiente acadêmico/demonstração com dados fictícios | Usar SQL Server/PostgreSQL com TDE ou criptografia de disco em produção |
| E-mail transacional apenas registrado em log | Sem provedor SMTP configurado no ambiente acadêmico | Conectar provedor real (SMTP/SendGrid) mantendo a interface `IEmailSender` |
| HTTP local (sem TLS) | Execução local de desenvolvimento | Habilitar HTTPS em produção |
| Dados de saúde mantidos além da conta ativa (prontuário) | Obrigação legal de guarda de prontuários | Definir tabela de prazos com assessoria jurídica e descarte automatizado |
| Conformidade depende de análise jurídica/organizacional | Escopo técnico do projeto | Revisão periódica com encarregado de dados |

## 3. Conclusão

Os controles implementados (Aulas 10–14) reduzem os riscos prioritários
identificados a um nível aceitável para o ambiente acadêmico. Em produção,
os itens da seção 2 devem ser endereçados antes da publicação.

# Política de Privacidade — HealthMap (MedCloud)

Última revisão: 29/11/2026

Versão resumida para usuários em: `pages/Privacidade/Privacidade.html` (Aviso de Privacidade).

## 1. Controlador e finalidade

O HealthMap é um sistema acadêmico de agendamento de consultas. Os dados
pessoais e de saúde são tratados exclusivamente para:

- criação e manutenção da conta do usuário;
- agendamento, confirmação, cancelamento e reagendamento de consultas;
- registro de histórico médico do atendimento;
- envio de lembretes e comunicações transacionais (confirmação de e-mail e
  redefinição de senha);
- segurança da informação e auditoria de acessos a prontuários.

## 2. Bases legais

- **Execução de contrato** (LGPD, art. 7º, V) — cadastro e agendamento.
- **Proteção da saúde** (LGPD, art. 11, II, "g") — dados sensíveis de saúde.
- **Consentimento** (LGPD, art. 7º, I) — notificações por e-mail; o consentimento
  é coletado no cadastro, registrado com data/hora e pode ser revogado.
- **Obrigação legal e exercício regular de direitos** (art. 7º, II e VI) —
  guarda de prontuário e registros de auditoria.

## 3. Dados tratados

Ver o inventário completo em [mapeamento-dados.md](mapeamento-dados.md).

## 4. Compartilhamento

Os dados não são vendidos nem compartilhados com terceiros. O acesso interno
segue o princípio do menor privilégio:

| Perfil | Pode acessar |
|--------|--------------|
| Paciente | Apenas os próprios dados, consultas e histórico |
| Médico | Apenas consultas e prontuários de pacientes com vínculo de atendimento (suas consultas) |
| Secretária/Administrador | Dados administrativos necessários à operação e à auditoria |

## 5. Segurança

- Senhas com hash PBKDF2/SHA-256 e salt único.
- Sessões e tokens (confirmação de e-mail e redefinição de senha) aleatórios,
  temporários, de uso único e armazenados apenas como hash.
- Autorização aplicada no backend em todas as consultas a prontuários.
- Auditoria de tentativas de acesso (permitidas e negadas).
- CORS restrito a origens configuradas.

## 6. Retenção e descarte

- Conta ativa: dados mantidos enquanto durar a relação com o serviço.
- Auditoria de acessos: **180 dias** (configurável), com descarte automático.
- Sessões e tokens: expiram automaticamente e são marcados como usados/revogados.
- Solicitação de exclusão: os dados pessoais são **anonimizados** e a conta é
  desativada (`POST /api/lgpd/anonimizar`), respeitados os prazos legais de
  guarda de prontuário.

## 7. Direitos do titular (LGPD, art. 18)

- Confirmação e acesso: `GET /api/lgpd/exportar` exporta todos os dados do titular.
- Correção: edição do próprio perfil.
- Anonimização, bloqueio ou eliminação: `POST /api/lgpd/anonimizar`.
- Revogação do consentimento: a qualquer momento; contatar o encarregado.

## 8. Encarregado (DPO)

Contato acadêmico do projeto HealthMap (ver `README.md`, seção Equipe).

## 9. Revisão

Esta política deve ser revisada a cada mudança relevante no tratamento de
dados ou na legislação aplicável.

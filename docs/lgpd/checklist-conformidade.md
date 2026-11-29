# LGPD — Checklist de Conformidade (Aula 12)

Projeto: **HealthMap (MedCloud)** · Última revisão: 29/11/2026

Legenda: ✅ implementado · ⚠️ parcial/pendente de ambiente de produção

## 1. Mapeamento e bases legais

- ✅ Inventário de dados pessoais e sensíveis: [mapeamento-dados.md](mapeamento-dados.md)
- ✅ Bases legais e finalidades documentadas por categoria
- ✅ Fluxo de dados documentado (cadastro → atendimento → segurança)
- ✅ Dados sensíveis de saúde tratados sob o art. 11, II, "g"
- ⚠️ Revisão jurídica final dos prazos de guarda de prontuário

## 2. Transparência e direitos do titular

- ✅ Aviso de privacidade exibido no cadastro (link para `pages/Privacidade`)
- ✅ Consentimento obrigatório e registrado com data/hora (`ConsentimentoLgpdEm`)
- ✅ Exportação dos próprios dados: `GET /api/lgpd/exportar`
- ✅ Anonimização/desativação da conta: `POST /api/lgpd/anonimizar`
- ✅ Correção dos próprios dados (perfil)
- ✅ Mensagens anti-enumeração em "esqueci minha senha" e reenvio de confirmação

## 3. Minimização e proteção

- ✅ Apenas dados necessários para o agendamento/atendimento
- ✅ Senhas com hash PBKDF2/SHA-256 (nunca em texto claro no backend)
- ✅ Tokens aleatórios, temporários, de uso único e armazenados como hash
- ✅ `senhaHash` nunca exposto nas respostas da API
- ✅ Acesso a prontuários restrito ao médico responsável (backend)
- ✅ Registro de tentativas de acesso (permitidas/negadas)
- ⚠️ Criptografia em repouso do banco (produção)
- ⚠️ HTTPS/TLS (produção; ambiente local usa HTTP)

## 4. Retenção e descarte

- ✅ Tabela de retenção: [retencao-descarte.md](retencao-descarte.md)
- ✅ Descarte automático de auditoria (180 dias, configurável)
- ✅ Sessões e tokens expiram e são invalidados após uso
- ✅ Anonimização irreversível no exercício do direito de eliminação
- ⚠️ Descarte automatizado de prontuário após prazo legal (requer definição jurídica)

## 5. Segurança (revisão de acessos e privilégios)

- ✅ Autenticação por sessão com token validado no backend
- ✅ Autorização por perfil (admin, médico, paciente, secretária)
- ✅ Isolamento entre médicos testado ([SegurancaApiTests](../../tests/HealthMap.Api.Tests/SegurancaApiTests.cs))
- ✅ Logout e revogação de sessões na troca de senha
- ✅ CORS restrito a origens configuradas
- ⚠️ Rate limiting de login (produção)

## 6. Avaliação de riscos

- ✅ Matriz de riscos e controles: [avaliacao-riscos.md](avaliacao-riscos.md)
- ✅ Riscos residuais documentados com plano de tratamento

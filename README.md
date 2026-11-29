# 🏥 HealthMap (MedCloud)

Sistema de agendamento de consultas médicas para clínicas e profissionais de saúde. Permite o cadastro e a gestão de médicos, pacientes e consultas, com painéis específicos para cada perfil de usuário (médico, paciente e administrador), agendamento, acompanhamento de consultas e envio de notificações por e-mail.

> O sistema também é referenciado como **MedCloud** (namespaces em JavaScript, servidor e camada de dados). Trata-se do mesmo produto.

---

## 👥 Equipe

| Integrante | RA |
|------------|-----|
| Heloiza Custodio | 06009234 |
| Larissa Ferreira | 06011175 |
| Rafael de Alcantara | 06010477 |

---

## 📋 Sumário

- [Visão Geral](#-visão-geral)
- [Funcionalidades](#-funcionalidades)
- [Tecnologias Utilizadas](#-tecnologias-utilizadas)
- [Arquitetura do Sistema](#-arquitetura-do-sistema)
- [Requisitos](#-requisitos)
- [Como Executar](#-como-executar)
- [Banco de Dados (SQL)](#-banco-de-dados-sql)
- [Credenciais de Demonstração](#-credenciais-de-demonstração)
- [Estrutura de Pastas](#-estrutura-de-pastas)
- [Modelo de Dados](#-modelo-de-dados)
- [Configuração de E-mail](#-configuração-de-e-mail)
- [Manual do Usuário](#-manual-do-usuário)

---

## 🌐 Visão Geral

O HealthMap é um aplicativo web de agendamento médico dividido em dois grandes blocos:

- **Frontend (SPA)** — interface em HTML, CSS e JavaScript puro (sem frameworks), executada diretamente no navegador.
- **Backend (.NET)** — API em .NET estruturada em camadas (Domain, Infrastructure e Api), responsável pela persistência dos dados em um banco SQL (SQLite via Entity Framework Core).

O sistema atende a três perfis de usuário, cada um com funcionalidades e telas próprias:

| Perfil | Descrição |
|--------|-----------|
| **Médico** | Gerencia consultas, agenda horários e acompanha seus pacientes. |
| **Paciente** | Agenda consultas, acompanha seu histórico e gerencia seu perfil. |
| **Administrador** | Gerencia usuários, médicos, pacientes, consultas e relatórios do sistema. |

---

## ✨ Funcionalidades

- **Autenticação e controle de acesso** — login com perfis distintos, sessão validada no backend e redirecionamento para o painel correto.
- **Controle de acesso por médico (Aula 11)** — cada médico acessa somente as consultas e os prontuários dos pacientes com vínculo de atendimento; tentativas negadas são registradas em auditoria.
- **Cadastro de usuários** — médicos, pacientes e secretários, com confirmação de senha e consentimento LGPD.
- **Confirmação de e-mail (Aula 13)** — token aleatório, temporário (24 h) e de uso único, validado no servidor; login bloqueado até a confirmação.
- **Redefinição de senha por e-mail (Aula 14)** — token aleatório, temporário (1 h) e de uso único; invalidação após o uso e revogação de sessões; mensagens anti-enumeração.
- **Agendamento de consultas** — com validação de conflito de horário por médico.
- **Reagendamento e cancelamento** de consultas.
- **Painéis (dashboards)** por perfil, com visão de calendário e estatísticas.
- **Gestão administrativa** — usuários, médicos, pacientes, consultas e auditoria.
- **LGPD (Aula 12)** — aviso de privacidade, consentimento registrado, exportação e anonimização dos dados do titular (`/api/lgpd/*`), retenção de auditoria configurável.
- **Notificações por e-mail** — agendamento automático de envio com múltiplos provedores (EmailJS, SMTP, SendGrid, Mailgun, Resend).
- **Modo escuro** e design responsivo.

---

## 🛠 Tecnologias Utilizadas

| Camada | Tecnologias |
|--------|-------------|
| Frontend | HTML5, CSS3, JavaScript (ES6+) |
| Backend | .NET (C#), ASP.NET Core Minimal API |
| Persistência | SQL (SQLite via Entity Framework Core) |
| E-mail | EmailJS, SMTP (Nodemailer), SendGrid, Mailgun, Resend |
| Servidor auxiliar | Node.js + Express (opcional, apenas para SMTP) |

---

## 🏗 Arquitetura do Sistema

O backend .NET segue o padrão de **camadas**, separando responsabilidades:

```
HealthMap.sln
├── src/
│   ├── HealthMap.Domain/        # Entidades, interface (contratos) e regras de negócio
│   ├── HealthMap.Infrastructure/ # Implementação de repositórios e persistência SQL (EF Core)
│   └── HealthMap.Api/           # API (endpoints, DTOs, middleware)
├── js/                          # Frontend (SPA em JavaScript puro)
├── pages/                       # Páginas HTML
├── styles/                      # Estilos e design system
└── server/                      # Servidor Node.js (opcional, para SMTP)
```

### Camadas do backend

1. **Domain** — entidades de domínio (Consulta, Medico, Paciente, Usuario etc.), interfaces de repositório e serviços de regra de negócio.
2. **Infrastructure** — repositórios concretos que implementam as interfaces, com persistência em banco SQL (SQLite via `AppDbContext`, EF Core).
3. **Api** — camada de apresentação, com `Endpoints`, `DTOs` e `Middleware` de tratamento de erros.

---

## 📦 Requisitos

- **Frontend**: qualquer navegador moderno e um servidor estático (ex.: `npx serve`).
- **Backend .NET**: [.NET SDK 8.0+](https://dotnet.microsoft.com/download).
- **Servidor de e-mail (opcional)**: [Node.js](https://nodejs.org/) 18+.

---

## ▶️ Como Executar

### 1. Frontend

O frontend não possui etapa de build. Basta servir a raiz do repositório por HTTP e abrir o `index.html` (que redireciona para a tela de login):

```bash
npx serve .
```

> Evite abrir as páginas diretamente via `file://`, pois o JavaScript usa caminhos relativos.

### 2. Backend .NET

```bash
dotnet restore
dotnet run --project src/HealthMap.Api
```

A API inicia por padrão em `http://localhost:5177` (configuração em `src/HealthMap.Api/Properties/launchSettings.json`).

Ao iniciar, o banco de dados SQL (SQLite) é criado e populado automaticamente com os dados de demonstração — veja [Banco de Dados (SQL)](#-banco-de-dados-sql).

### 3. Servidor de e-mail (opcional)

Necessário apenas para o modo SMTP:

```bash
cd server
npm install
npm start
```

O servidor escuta na porta `3000` por padrão (configurável via variável `BACKEND_PORT`).

### 4. Testes

O repositório inclui três suítes de testes, cobrindo também os fluxos de
segurança das Aulas 11, 13, 14 e 15:

| Suíte | Caminho | Comando | Cobre |
|-------|---------|---------|-------|
| Testes unitários (Domain) | `tests/HealthMap.Domain.Tests` | `dotnet test tests/HealthMap.Domain.Tests` | Regras de conta, tokens, controle de acesso por perfil |
| Testes de integração (API) | `tests/HealthMap.Api.Tests` | `dotnet test tests/HealthMap.Api.Tests` | Autenticação, isolamento entre médicos, prontuários, auditoria, cadastro, confirmação de e-mail, redefinição de senha |
| Testes do frontend (node:test) | `tests/HealthMap.Frontend.Tests` | `cd tests/HealthMap.Frontend.Tests && npm test` | Camada `MedCloud` em modo offline e integrada (mock do XHR) |

Para executar todos os testes .NET de uma vez:

```bash
dotnet test HealthMap.sln
```

Os testes de integração usam um banco SQLite temporário e isolado — o arquivo
`src/HealthMap.Api/healthmap.db` nunca é modificado durante os testes. Os
projetos de teste usam `RollForward=LatestMajor`, permitindo executá-los em
máquinas com runtime .NET mais recente que o `net9.0`.

---

## 🗄 Banco de Dados (SQL)

O backend persiste os dados em um banco SQL — **SQLite** por padrão, via **Entity Framework Core**. Nenhuma configuração extra é necessária: ao iniciar a API, o esquema é criado (`EnsureCreated`) e populado automaticamente com os dados de demonstração (mesmas credenciais abaixo).

### Como habilitar / usar

1. O banco é criado automaticamente no primeiro `dotnet run` da API (arquivo `src/HealthMap.Api/healthmap.db`).
2. Para um banco **novo/limpo**, basta apagar o arquivo `healthmap.db` e reiniciar a API — o esquema e o seed são recriados.
3. Para apontar para outro banco, sobrescreva a connection string via configuração:

```json
{
  "ConnectionStrings": {
    "HealthMap": "Data Source=healthmap.db"
  }
}
```

ou via variável de ambiente:

```bash
ConnectionStrings__HealthMap="Data Source=caminho/para/outro.db" dotnet run --project src/HealthMap.Api
```

> A connection string é injetável, o que permite trocar o SQLite por outro banco relacional (PostgreSQL, SQL Server etc.) futuramente, alterando apenas o provider do `DbContext`.

### Estrutura

- **`AppDbContext`** (`src/HealthMap.Infrastructure/Persistence/AppDbContext.cs`) — mapeia as 11 entidades, com chaves primárias, índices únicos (email, CPF, CRM, nome) e relacionamentos (perfis 1:1 com `Usuario`, FKs de consulta/agendamento etc.).
- **`Ef*Repository`** (`src/HealthMap.Infrastructure/Repositories/`) — repositórios do EF Core que implementam as mesmas interfaces do Domain.
- **`DatabaseSeeder`** (`src/HealthMap.Api/data/DatabaseSeeder.cs`) — cria o esquema e popula os dados demo com senhas hasheadas (PBKDF2).

> Os repositórios/`JsonDatabase` antigos foram mantidos no código (por referência), porém não são mais utilizados no `Program.cs`.

---

## 🔐 Segurança, Controle de Acesso e LGPD (Aulas 11–14)

### Autenticação e sessões

- `POST /api/auth/login` valida as credenciais (hash PBKDF2) e cria uma **sessão**
  com token aleatório de 256 bits — apenas o hash SHA-256 é persistido.
- Demais endpoints exigem o header `Authorization: Bearer <token>`; tokens
  inválidos/expirados recebem **401** e a tentativa é auditada.
- `POST /api/auth/logout` revoga a sessão; a redefinição de senha revoga todas.

### Controle de acesso por médico

| Recurso | Médico | Paciente | Secretária | Admin |
|---------|--------|----------|------------|-------|
| `GET /api/consultas` | apenas as próprias | apenas as suas | todas | todas |
| `GET /api/consultas/{id}` | apenas se responsável | apenas se for o paciente | sim | sim |
| cancelar/concluir/reagendar | apenas se responsável | não | não | sim |
| `GET /api/pacientes` | apenas pacientes com vínculo de atendimento | apenas o próprio | todas | todos |
| `GET /api/pacientes/{id}` e `/{id}/historico` (prontuário) | apenas com vínculo de atendimento | apenas o próprio | sim | sim |
| `GET /api/auditoria` | apenas os próprios registros | não | não | todos |

Tentativas **negadas** retornam `403` e são gravadas em `RegistrosAuditoria`
(usuário, perfil, ação, recurso, motivo, IP e horário).

### Fluxos de conta

- **Cadastro** (`POST /api/auth/register-paciente|medico|secretaria`): valida
  formato/unicidade do e-mail, exige confirmação de senha (mínimo 8 caracteres)
  e consentimento LGPD; gera token de confirmação de e-mail (24 h, uso único).
- **Confirmação de e-mail**: `POST /api/auth/confirmar-email` e
  `POST /api/auth/reenviar-confirmacao` (intervalo mínimo de 60 s). O login é
  bloqueado (`403 EMAIL_NAO_CONFIRMADO`) até a confirmação.
- **Redefinição de senha**: `POST /api/auth/esqueci-senha` (anti-enumeração),
  `GET /api/auth/validar-token-reset` e `POST /api/auth/redefinir-senha`
  (token de 1 h, uso único; revoga sessões após o uso).

Em desenvolvimento (`Email:DevMode=true`), as respostas incluem `_devToken`
para validar os fluxos sem servidor de e-mail real.

### LGPD

- Aviso de privacidade: `pages/Privacidade/Privacidade.html` (link no login e
  nos cadastros, com consentimento obrigatório registrado em `ConsentimentoLgpdEm`).
- Direitos do titular: `GET /api/lgpd/exportar` (portabilidade/acesso) e
  `POST /api/lgpd/anonimizar` (eliminação/anonimização + revogação de sessões).
- Retenção de auditoria: 180 dias por padrão (`Privacidade:RetencaoAuditoriaDias`),
  com descarte automático na inicialização.
- Documentação completa em [`docs/lgpd/`](docs/lgpd/): mapeamento de dados,
  avaliação de riscos, política de privacidade, retenção/descarte e checklist.

---

## 🔑 Credenciais de Demonstração

**Backend .NET (banco SQL):**

| Perfil | E-mail | Senha |
|--------|--------|-------|
| Administrador | `admin@healthmap.com` | `admin123` |
| Médico 1 | `medico@gmail.com` | `123` |
| Médico 2 | `ana.costa@healthmap.com` | `123` |
| Paciente 1 | `paciente@gmail.com` | `123` |
| Paciente 2 | `joao.santos@healthmap.com` | `123` |
| Secretária | `secretaria@gmail.com` | `123` |

**Frontend SPA (modo demonstração offline — fallback quando a API não está disponível):**

| Perfil | E-mail | Senha |
|--------|--------|-------|
| Administrador | `admin@medcloud.com` | `admin123` |
| Médico | `medico@gmail.com` | `123` |
| Paciente | `paciente@gmail.com` | `123` |

---

## 📁 Estrutura de Pastas

```
HealthMap/
├── index.html                    # Redireciona para a tela de login
├── js/                           # Camada de dados e utilitários (SPA)
│   ├── data.js                   # Camada de dados (MedCloud)
│   ├── app.js                    # Utilitários compartilhados
│   ├── email-service.js          # Serviço de e-mail (MedCloudEmail)
│   └── notification-worker.js    # Worker de notificações
├── styles/                       # Design system e estilos
├── pages/                        # Páginas HTML (uma pasta por página)
├── src/                          # Backend .NET em camadas
│   ├── HealthMap.Domain/
│   ├── HealthMap.Infrastructure/
│   └── HealthMap.Api/
├── server/                       # Servidor Node.js (opcional, SMTP)
├── docs/                         # Documentos e diagramas auxiliares
├── images/                       # Imagens estáticas
└── plans/                        # Documentos de planejamento
```

---

## 🗃 Modelo de Dados

### Entidades principais

- **Usuarios** — base comum (`administradores`, `medicos`, `pacientes`), com `id`, `nome`, `email`, `senha`, `telefone`, `foto`.
- **Medico** — adiciona `crm` e `especialidade`.
- **Paciente** — adiciona `cpf`.
- **Consulta** — `pacienteId`, `medicoId`, `data`, `hora`, `status`, `observacoes`, `criadaEm`.

### Estados de consulta

| Status | Significado |
|--------|-------------|
| `pendente` | Aguardando confirmação |
| `confirmada` | Confirmada |
| `concluida` | Realizada |
| `cancelada` | Cancelada |
| `reagendada` | Remarcada |

---

## 📧 Configuração de E-mail

As configurações de e-mail são armazenadas no `localStorage` (não apenas em `.env`) e podem ser editadas na tela de configurações do administrador. O serviço `email-service.js` lê as chaves diretamente do armazenamento local.

Provedores suportados:

- EmailJS
- SMTP (via servidor backend)
- SendGrid
- Mailgun
- Resend

---

## 📖 Manual do Usuário

### Acessar o sistema

1. Abra a aplicação no navegador (veja [Como Executar](#-como-executar)).
2. Informe as credenciais do perfil desejado (veja [Credenciais de Demonstração](#-credenciais-de-demonstração)).
3. Você será redirecionado ao painel correspondente ao seu perfil.

### Como médico

- Acesse o painel (`Dashboard`) para ver suas consultas e estatísticas.
- Em `Consultas`, visualize e gerencie seus agendamentos.
- Em `Pacientes`, veja a lista de pacientes atendidos.
- Edite seu perfil em `Perfil`.

### Como paciente

- Agende uma consulta em `Nova Consulta` (escolha a especialidade e o médico).
- Acompanhe seus agendamentos em `Minhas Consultas`.
- Gerencie seu perfil em `Perfil`.

### Como administrador

- Gerencie usuários, médicos e pacientes.
- Controle as consultas e realize novos agendamentos.
- Consulte relatórios e estatísticas.
- Configure o envio de e-mails.

---

## ⚠️ Observações

- No backend, as senhas são armazenadas como hash (**PBKDF2/SHA-256**) e os
  tokens de sessão/confirmação/redefinição são armazenados apenas como hash.
- O frontend SPA integra-se à API .NET quando ela está disponível; sem a API,
  entra em modo demonstração offline (localStorage, senhas em texto puro —
  apenas para fins didáticos). Nesse modo, cadastro/confirmação/redefinição
  são simulados localmente com as mesmas validações.
- Em desenvolvimento, `Email:DevMode=true` faz as respostas de confirmação de
  e-mail/redefinição incluírem `_devToken` para validar os fluxos sem SMTP.
- O worker de notificações executa uma checagem a cada 60 segundos.
- Os dados das consultas de demonstração usam datas relativas à data atual, mantendo-as sempre "frescas".
- A documentação LGPD está em [`docs/lgpd/`](docs/lgpd/); o cronograma das
  Aulas 10–15 e o estado de cada entrega estão em [`plans/cronograma.md`](plans/cronograma.md).

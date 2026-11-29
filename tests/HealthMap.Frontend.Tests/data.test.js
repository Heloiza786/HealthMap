'use strict';

/*
 * Testes da camada de dados do frontend (MedCloud / js/data.js)
 * Executados com o test runner nativo do Node: `node --test`
 */

const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const DATA_JS_PATH = path.join(__dirname, '..', '..', 'js', 'data.js');
const dataJsSource = fs.readFileSync(DATA_JS_PATH, 'utf8');

// ── Mocks de ambiente de navegador ──
function createLocalStorageMock() {
  const store = new Map();
  return {
    getItem: (key) => (store.has(key) ? store.get(key) : null),
    setItem: (key, value) => store.set(key, String(value)),
    removeItem: (key) => store.delete(key),
    clear: () => store.clear(),
  };
}

function createWindowMock() {
  return {
    location: {
      origin: 'http://localhost:3000',
      pathname: '/pages/EsqueciSenha/EsqueciSenha.html',
    },
  };
}

function createEmailServiceMock() {
  return {
    buildPasswordResetEmail: (link) => ({ html: link, text: link }),
    buildAppointmentReminderEmail: () => ({ html: '', text: '' }),
    sendEmail: async () => ({ success: true }),
  };
}

/**
 * Mock síncrono de XMLHttpRequest para simular o back-end .NET nos testes
 * dos fluxos integrados (Aula 15). Cada rota recebe o corpo JSON já parseado.
 */
function createApiXhrMock(routes) {
  return class MockXhr {
    constructor() {
      this.status = 0;
      this.responseText = '';
      this.requestHeaders = {};
    }

    open(method, url) {
      this.method = method;
      this.url = url;
    }

    setRequestHeader(key, value) {
      this.requestHeaders[key] = value;
    }

    send(body) {
      const parsed = body ? JSON.parse(body) : null;
      const handler = routes[`${this.method} ${this.url}`] || routes[this.url];
      const response = handler
        ? handler(parsed, this.requestHeaders)
        : { status: 404, body: { error: 'Rota não encontrada' } };
      this.status = response.status || 200;
      this.responseText = JSON.stringify(response.body ?? null);
    }
  };
}

/** Carrega uma nova instância do MedCloud com armazenamento limpo. */
function loadMedCloud({ apiRoutes } = {}) {
  globalThis.localStorage = createLocalStorageMock();
  globalThis.window = createWindowMock();
  globalThis.MedCloudEmail = createEmailServiceMock();
  globalThis.XMLHttpRequest = apiRoutes ? createApiXhrMock(apiRoutes) : undefined;

  // Envolve o IIFE para que "const MedCloud" não colida entre chamadas.
  const wrapped = `(function () {\n${dataJsSource}\nglobalThis.__MedCloud = MedCloud;\n})();`;
  vm.runInThisContext(wrapped, { filename: 'data.js' });

  const instance = globalThis.__MedCloud;
  delete globalThis.__MedCloud;
  return instance;
}

function hoje() {
  return new Date().toISOString().split('T')[0];
}

function daquiA(dias) {
  const d = new Date();
  d.setDate(d.getDate() + dias);
  return d.toISOString().split('T')[0];
}

function ontem() {
  return daquiA(-1);
}

// ════════════════════════════════════════════════════════════════════
// Autenticação
// ════════════════════════════════════════════════════════════════════

test('login com credenciais válidas de admin retorna sucesso e tipo admin', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.login('admin@medcloud.com', 'admin123');

  assert.equal(result.success, true);
  assert.equal(result.user.tipo, 'admin');
  assert.equal(MedCloud.getCurrentUser().email, 'admin@medcloud.com');
});

test('login com credenciais válidas de médico retorna tipo medico', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.login('medico@gmail.com', '123');

  assert.equal(result.success, true);
  assert.equal(result.user.tipo, 'medico');
  assert.equal(MedCloud.isMedico(), true);
});

test('login com credenciais válidas de paciente retorna tipo paciente', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.login('paciente@gmail.com', '123');

  assert.equal(result.success, true);
  assert.equal(result.user.tipo, 'paciente');
  assert.equal(MedCloud.isPaciente(), true);
});

test('login com senha incorreta retorna erro', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.login('paciente@gmail.com', 'senha-errada');

  assert.equal(result.success, false);
  assert.ok(result.error);
  assert.equal(MedCloud.isLoggedIn(), false);
});

test('logout limpa o usuário atual', () => {
  const MedCloud = loadMedCloud();
  MedCloud.login('admin@medcloud.com', 'admin123');

  MedCloud.logout();

  assert.equal(MedCloud.isLoggedIn(), false);
});

// ════════════════════════════════════════════════════════════════════
// Consultas: criação, cancelamento, conclusão e reagendamento
// ════════════════════════════════════════════════════════════════════

test('criarConsulta com dados válidos cria consulta pendente', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(10), '09:30', 'Rotina');

  assert.equal(result.success, true);
  assert.equal(result.consulta.status, 'pendente');
  assert.equal(result.consulta.pacienteId, 'pac-1');
  assert.equal(result.consulta.medicoId, 'med-2');
});

test('criarConsulta com data passada retorna erro', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.criarConsulta('pac-1', 'med-2', ontem(), '09:30', '');

  assert.equal(result.success, false);
  assert.match(result.error, /futura/);
});

test('criarConsulta com conflito de médico/data/hora retorna erro', () => {
  const MedCloud = loadMedCloud();
  // O seed possui consulta confirmada do med-1 hoje às 10:00.
  const result = MedCloud.criarConsulta('pac-1', 'med-1', hoje(), '10:00', '');

  assert.equal(result.success, false);
  assert.match(result.error, /Já existe uma consulta/);
});

test('criarConsulta ignora consulta cancelada na verificação de conflito', () => {
  const MedCloud = loadMedCloud();
  const cancelada = MedCloud.getConsultaById('cons-4'); // cancelada no seed

  assert.equal(cancelada.status, 'cancelada');
  const result = MedCloud.criarConsulta(cancelada.pacienteId, cancelada.medicoId, cancelada.data, cancelada.hora, '');

  assert.equal(result.success, true);
});

test('cancelarConsulta atualiza o status para cancelada', () => {
  const MedCloud = loadMedCloud();

  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');
  const result = MedCloud.cancelarConsulta(criada.consulta.id);

  assert.equal(result.success, true);
  assert.equal(MedCloud.getConsultaById(criada.consulta.id).status, 'cancelada');
});

test('cancelarConsulta inexistente retorna erro', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.cancelarConsulta('cons-inexistente');

  assert.equal(result.success, false);
  assert.match(result.error, /não encontrada/);
});

test('cancelarConsulta concluída retorna erro (regra de negócio)', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');
  MedCloud.concluirConsulta(criada.consulta.id);

  const result = MedCloud.cancelarConsulta(criada.consulta.id);

  assert.equal(result.success, false);
  assert.match(result.error, /concluída/);
});

test('concluirConsulta atualiza o status para concluida', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');

  const result = MedCloud.concluirConsulta(criada.consulta.id);

  assert.equal(result.success, true);
  assert.equal(MedCloud.getConsultaById(criada.consulta.id).status, 'concluida');
});

test('concluirConsulta cancelada retorna erro (regra de negócio)', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');
  MedCloud.cancelarConsulta(criada.consulta.id);

  const result = MedCloud.concluirConsulta(criada.consulta.id);

  assert.equal(result.success, false);
  assert.match(result.error, /cancelada/);
});

test('reagendarConsulta atualiza data, hora e define status reagendada', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');

  const result = MedCloud.reagendarConsulta(criada.consulta.id, daquiA(10), '15:00');

  assert.equal(result.success, true);
  const atualizada = MedCloud.getConsultaById(criada.consulta.id);
  assert.equal(atualizada.status, 'reagendada');
  assert.equal(atualizada.data, daquiA(10));
  assert.equal(atualizada.hora, '15:00');
});

test('reagendarConsulta com data passada retorna erro', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');

  const result = MedCloud.reagendarConsulta(criada.consulta.id, ontem(), '10:00');

  assert.equal(result.success, false);
  assert.match(result.error, /futura/);
});

test('reagendarConsulta com conflito retorna erro', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');
  // Segunda consulta no mesmo médico, em outro horário.
  MedCloud.criarConsulta('pac-2', 'med-2', daquiA(10), '10:00', '');

  const result = MedCloud.reagendarConsulta(criada.consulta.id, daquiA(10), '10:00');

  assert.equal(result.success, false);
  assert.match(result.error, /Já existe uma consulta/);
});

test('reagendarConsulta concluída retorna erro (regra de negócio)', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');
  MedCloud.concluirConsulta(criada.consulta.id);

  const result = MedCloud.reagendarConsulta(criada.consulta.id, daquiA(10), '10:00');

  assert.equal(result.success, false);
  assert.match(result.error, /concluída/);
});

// ════════════════════════════════════════════════════════════════════
// Consultas: filtros e estatísticas
// ════════════════════════════════════════════════════════════════════

test('getConsultasFuturasPaciente exclui canceladas', () => {
  const MedCloud = loadMedCloud();

  const futuras = MedCloud.getConsultasFuturasPaciente('pac-1');

  assert.ok(futuras.length > 0);
  assert.ok(futuras.every((c) => c.status !== 'cancelada'));
});

test('getConsultasByMedico retorna apenas consultas do médico', () => {
  const MedCloud = loadMedCloud();

  const consultas = MedCloud.getConsultasByMedico('med-1');

  assert.ok(consultas.length > 0);
  assert.ok(consultas.every((c) => c.medicoId === 'med-1'));
});

test('getStatsPaciente conta consultas reagendadas como agendadas', () => {
  const MedCloud = loadMedCloud();
  const criada = MedCloud.criarConsulta('pac-1', 'med-2', daquiA(5), '08:00', '');
  MedCloud.reagendarConsulta(criada.consulta.id, daquiA(10), '10:00');

  const stats = MedCloud.getStatsPaciente('pac-1');

  assert.ok(stats.agendadas >= 1);
});

test('getStatsAdmin retorna contadores do sistema', () => {
  const MedCloud = loadMedCloud();

  const stats = MedCloud.getStatsAdmin();

  assert.ok(stats.totalMedicos >= 3);
  assert.ok(stats.totalPacientes >= 4);
  assert.ok(stats.totalConsultas >= 10);
});

// ════════════════════════════════════════════════════════════════════
// Recuperação de senha (anti-enumeração de contas)
// ════════════════════════════════════════════════════════════════════

test('solicitarResetSenha retorna sucesso mesmo para e-mail inexistente', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.solicitarResetSenha('nao@existe.com');

  assert.equal(result.success, true);
  assert.equal(result._devToken, undefined);
});

test('solicitarResetSenha para e-mail existente cria token válido', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.solicitarResetSenha('paciente@gmail.com');

  assert.equal(result.success, true);
  assert.ok(result._devToken);
  const validacao = MedCloud.validarToken(result._devToken);
  assert.equal(validacao.success, true);
  assert.equal(validacao.email, 'paciente@gmail.com');
});

test('redefinirSenha com token válido altera a senha e invalida o token', () => {
  const MedCloud = loadMedCloud();
  const solicitacao = MedCloud.solicitarResetSenha('paciente@gmail.com');

  const result = MedCloud.redefinirSenha(solicitacao._devToken, 'novaSenha');

  assert.equal(result.success, true);
  const loginAntigo = MedCloud.login('paciente@gmail.com', '123');
  assert.equal(loginAntigo.success, false);
  const loginNovo = MedCloud.login('paciente@gmail.com', 'novaSenha');
  assert.equal(loginNovo.success, true);

  const reuso = MedCloud.redefinirSenha(solicitacao._devToken, 'outra');
  assert.equal(reuso.success, false);
});

test('redefinirSenha com senha menor que 8 caracteres retorna erro', () => {
  const MedCloud = loadMedCloud();
  const solicitacao = MedCloud.solicitarResetSenha('paciente@gmail.com');

  const result = MedCloud.redefinirSenha(solicitacao._devToken, '12', '12');

  assert.equal(result.success, false);
  assert.match(result.error, /pelo menos 8/);
});

// ════════════════════════════════════════════════════════════════════
// Gestão de dados
// ════════════════════════════════════════════════════════════════════

test('criarMedico e criarPaciente adicionam registros com id único', () => {
  const MedCloud = loadMedCloud();

  const medico = MedCloud.criarMedico({ nome: 'Dr. Novo', email: 'novo@medcloud.com', crm: '111111-SP', especialidade: 'Ortopedia' });
  const paciente = MedCloud.criarPaciente({ nome: 'Novo Paciente', email: 'novo.paciente@email.com', cpf: '111.111.111-11' });

  assert.equal(medico.success, true);
  assert.equal(paciente.success, true);
  assert.ok(medico.user.id.startsWith('med-'));
  assert.ok(paciente.user.id.startsWith('pac-'));
});

test('searchPacientes filtra por nome ou email ou cpf', () => {
  const MedCloud = loadMedCloud();

  assert.ok(MedCloud.searchPacientes('Maria').some((p) => p.nome === 'Maria Oliveira'));
  assert.ok(MedCloud.searchPacientes('joao.santos@email.com').some((p) => p.email === 'joao.santos@email.com'));
  assert.ok(MedCloud.searchPacientes('987.654.321-00').some((p) => p.cpf === '987.654.321-00'));
});

test('resetData restaura os dados padrão', () => {
  const MedCloud = loadMedCloud();
  MedCloud.criarConsulta('pac-1', 'med-2', daquiA(10), '09:00', '');

  MedCloud.resetData();

  assert.equal(MedCloud.getConsultas().length, 10);
});

// ════════════════════════════════════════════════════════════════════
// Cadastro e confirmação de e-mail (Aula 13) — modo demonstração offline
// ════════════════════════════════════════════════════════════════════

test('registrarPaciente offline cria conta com e-mail não confirmado', () => {
  const MedCloud = loadMedCloud();

  const result = MedCloud.registrarPaciente({
    nome: 'Novo Paciente',
    email: 'novo.paciente@email.com',
    cpf: '111.111.111-11',
    telefone: '(11) 90000-0000',
    senha: 'senha123',
    confirmarSenha: 'senha123',
    consentimentoLgpd: true,
  });

  assert.equal(result.success, true);
  assert.equal(result.user.emailConfirmado, false);
});

test('login offline bloqueia conta com e-mail não confirmado', () => {
  const MedCloud = loadMedCloud();
  MedCloud.registrarPaciente({
    nome: 'Novo Paciente',
    email: 'novo.paciente@email.com',
    cpf: '111.111.111-11',
    telefone: '',
    senha: 'senha123',
    confirmarSenha: 'senha123',
    consentimentoLgpd: true,
  });

  const login = MedCloud.login('novo.paciente@email.com', 'senha123');

  assert.equal(login.success, false);
  assert.equal(login.code, 'EMAIL_NAO_CONFIRMADO');
  assert.match(login.error, /Confirme seu e-mail/);
});

test('confirmarEmail offline com token válido libera o login', () => {
  const MedCloud = loadMedCloud();
  MedCloud.registrarPaciente({
    nome: 'Novo Paciente',
    email: 'novo.paciente@email.com',
    cpf: '111.111.111-11',
    telefone: '',
    senha: 'senha123',
    confirmarSenha: 'senha123',
    consentimentoLgpd: true,
  });
  const reenvio = MedCloud.reenviarConfirmacao('novo.paciente@email.com');
  assert.equal(reenvio.success, true);

  const confirmacao = MedCloud.confirmarEmail(reenvio._devToken);

  assert.equal(confirmacao.success, true);
  const login = MedCloud.login('novo.paciente@email.com', 'senha123');
  assert.equal(login.success, true);
});

test('confirmarEmail offline rejeita token reutilizado e inválido', () => {
  const MedCloud = loadMedCloud();
  MedCloud.registrarPaciente({
    nome: 'Novo Paciente',
    email: 'novo.paciente@email.com',
    cpf: '111.111.111-11',
    telefone: '',
    senha: 'senha123',
    confirmarSenha: 'senha123',
    consentimentoLgpd: true,
  });
  const token = MedCloud.reenviarConfirmacao('novo.paciente@email.com')._devToken;
  MedCloud.confirmarEmail(token);

  const reuso = MedCloud.confirmarEmail(token);
  const invalido = MedCloud.confirmarEmail('token-invalido');

  assert.equal(reuso.success, false);
  assert.match(reuso.error, /inválido ou já utilizado/);
  assert.equal(invalido.success, false);
  assert.match(invalido.error, /inválido ou já utilizado/);
});

// ════════════════════════════════════════════════════════════════════
// Integração com o back-end .NET (Aula 15) — modo API
// ════════════════════════════════════════════════════════════════════

test('login via API usa perfil devolvido pelo backend e bloqueia e-mail não confirmado', () => {
  const routes = {
    'POST http://localhost:5177/api/auth/login': (body) => {
      if (body.email === 'nao.confirmado@x.com') {
        return { status: 403, body: { code: 'EMAIL_NAO_CONFIRMADO', error: 'Confirme seu e-mail antes de entrar.' } };
      }
      return {
        status: 200,
        body: {
          token: 'token-api',
          idUsuario: 'usr-1',
          nome: 'Maria Oliveira',
          email: body.email,
          perfil: 'paciente',
          emailConfirmado: true,
        },
      };
    },
    'GET http://localhost:5177/api/usuarios/': () => ({ status: 200, body: [] }),
    'GET http://localhost:5177/api/pacientes/': () => ({ status: 200, body: [] }),
    'GET http://localhost:5177/api/medicos/': () => ({ status: 200, body: [] }),
    'GET http://localhost:5177/api/consultas/': () => ({ status: 200, body: [] }),
    'GET http://localhost:5177/api/especialidades/': () => ({ status: 200, body: [] }),
  };
  const MedCloud = loadMedCloud({ apiRoutes: routes });

  const bloqueado = MedCloud.login('nao.confirmado@x.com', 'senha123');
  assert.equal(bloqueado.success, false);
  assert.equal(bloqueado.code, 'EMAIL_NAO_CONFIRMADO');

  const login = MedCloud.login('paciente@gmail.com', '123');
  assert.equal(login.success, true);
  assert.equal(login.user.tipo, 'paciente');
  assert.equal(globalThis.localStorage.getItem('healthmap_token'), 'token-api');
});

test('registrarPaciente via API retorna mensagem e token de confirmação do backend', () => {
  let confirmacaoEnviada = false;
  const routes = {
    'POST http://localhost:5177/api/auth/register-paciente': (body) => {
      assert.equal(body.confirmarSenha, body.senha);
      confirmacaoEnviada = true;
      return {
        status: 201,
        body: {
          usuarioId: 'usr-novo',
          emailConfirmado: false,
          message: 'Cadastro realizado! Enviamos um link de confirmação para o seu e-mail.',
          _devToken: 'token-confirmacao',
        },
      };
    },
  };
  const MedCloud = loadMedCloud({ apiRoutes: routes });

  const result = MedCloud.registrarPaciente({
    nome: 'Novo', email: 'novo@x.com', cpf: '111.111.111-11', telefone: '',
    senha: 'senha123', confirmarSenha: 'senha123', consentimentoLgpd: true,
  });

  assert.equal(result.success, true);
  assert.equal(confirmacaoEnviada, true);
  assert.equal(result.user._devToken, 'token-confirmacao');
});

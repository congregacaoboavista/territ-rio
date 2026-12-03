// Uma função por rota da API, agrupadas por recurso. Os nomes dos campos
// (enviados e recebidos) são em snake_case, como a API usa.
//
// Status de uma casa: 'livre' | 'falado' | 'cartas' | 'bloqueado'.
// Tipo de usuário: 'admin' | 'assistente'.

import { api } from './api';

const id = valor => encodeURIComponent(valor);

// ------------------------------------------------------------------ Sessão
export const authService = {
  /** { primeiro_acesso: boolean } — true quando ainda não existe nenhum usuário. */
  situacao: () => api.get('/auth/situacao'),
  /** { autenticado, usuario: { id, nome, login, tipo } | null } */
  sessao: () => api.get('/auth/eu'),
  /** Devolve { id, nome, login, tipo } e grava o cookie de sessão. */
  entrar: (login, senha) => api.post('/auth/entrar', { login, senha }),
  criarPrimeiroAdmin: ({ nome, login, senha }) => api.post('/auth/primeiro-admin', { nome, login, senha }),
  sair: () => api.post('/auth/sair'),
};

// ------------------------------------------------------------------ Territórios
export const territoriosService = {
  /** Público. [{ id, nome, bairro, quadras: [{ id, nome, enderecos: [{ status, is_bloqueado }] }] }] */
  listarResumo: () => api.get('/territorios/resumo'),
  /** Público. Um território no mesmo formato do listarResumo. */
  obterResumo: territorioId => api.get(`/territorios/${id(territorioId)}/resumo`),
  /** Logado. [{ id, nome, bairro }] */
  listar: () => api.get('/territorios'),
  /** Admin. Devolve { id }. */
  criar: ({ nome, bairro }) => api.post('/territorios', { nome, bairro: bairro || null }),
  atualizar: (territorioId, { nome, bairro }) => api.put(`/territorios/${id(territorioId)}`, { nome, bairro: bairro || null }),
  excluir: territorioId => api.delete(`/territorios/${id(territorioId)}`),
};

// ------------------------------------------------------------------ Quadras e ruas
export const quadrasService = {
  /** Logado. [{ id, nome, territorio_id }] */
  listar: () => api.get('/quadras'),
  /**
   * Público. { id, nome, territorio_id, territorio: { id, nome, bairro } | null,
   *            enderecos: [{ id, quadra_id, rua, numero, status, data_visita, is_bloqueado, ordem_rua, ordem }] }
   */
  obter: quadraId => api.get(`/quadras/${id(quadraId)}`),
  /** Admin. Devolve { id }. */
  criar: ({ territorio_id, nome }) => api.post('/quadras', { territorio_id, nome }),
  renomear: (quadraId, nome) => api.put(`/quadras/${id(quadraId)}`, { nome }),
  excluir: quadraId => api.delete(`/quadras/${id(quadraId)}`),
  /** Admin. Adiciona casas numa rua (nova ou existente) no fim da ordem. Devolve as casas criadas. */
  adicionarCasas: (quadraId, rua, numeros) => api.post(`/quadras/${id(quadraId)}/enderecos`, { rua, numeros }),
  renomearRua: (quadraId, ruaAtual, ruaNova) =>
    api.put(`/quadras/${id(quadraId)}/ruas`, { rua_atual: ruaAtual, rua_nova: ruaNova }),
  excluirRua: (quadraId, rua) => api.delete(`/quadras/${id(quadraId)}/ruas?nome=${encodeURIComponent(rua)}`),
  /** Admin. Lista com o nome de todas as ruas da quadra, na nova ordem. */
  reordenarRuas: (quadraId, ruas) => api.put(`/quadras/${id(quadraId)}/ordem-ruas`, { ruas }),
  /** Admin. Ids das casas (de uma ou mais ruas) na nova ordem. */
  reordenarCasas: (quadraId, ids) => api.put(`/quadras/${id(quadraId)}/ordem-casas`, { ids }),
};

// ------------------------------------------------------------------ Casas
export const enderecosService = {
  /** Logado. Todas as casas com { ..., quadra: { nome, territorio: { nome } } }. */
  listarPainel: () => api.get('/enderecos'),
  /**
   * Público. Sem login, só marca casa 'livre' (como falado/cartas/bloqueado).
   * Trocar ou desmarcar uma casa já marcada exige admin. Devolve a casa atualizada.
   */
  alterarStatus: (enderecoId, status) => api.put(`/enderecos/${id(enderecoId)}/status`, { status }),
  /** Admin. */
  editar: (enderecoId, { rua, numero }) => api.put(`/enderecos/${id(enderecoId)}`, { rua, numero }),
  /** Admin. */
  bloquear: enderecoId => api.post(`/enderecos/${id(enderecoId)}/bloquear`),
  /** Logado. Tira o bloqueio e deixa a casa livre ("Reativar"). */
  liberar: enderecoId => api.post(`/enderecos/${id(enderecoId)}/liberar`),
  /** Admin. */
  excluir: enderecoId => api.delete(`/enderecos/${id(enderecoId)}`),
};

// ------------------------------------------------------------------ Designações (logado)
export const designacoesService = {
  /**
   * { territorios: [{ id, nome, bairro }], quadras: [{ id, nome, territorio_id }],
   *   responsaveis (só ativos): [{ id, nome, tipo, cor, ordem, ativo, dia_semana, created_at }],
   *   designacoes: [{ id, territorio_id, responsavel_id, territorio_nome, responsavel_nome, responsavel_cor,
   *                   data_designacao, data_devolucao, observacao, created_at }],
   *   mapa: [{ territorio_id, x, y, w, h }] }
   */
  painel: () => api.get('/designacoes/painel'),
  /** Devolve { id, quadras_registradas }. 409 TERRITORIO_JA_DESIGNADO se já estiver com alguém. */
  designar: ({ territorio_id, responsavel_id, data_designacao = null, observacao = null }) =>
    api.post('/designacoes', { territorio_id, responsavel_id, data_designacao, observacao }),
  devolver: designacaoId => api.post(`/designacoes/${id(designacaoId)}/devolver`),
  /** Devolve { quantidade }. */
  devolverTodas: () => api.post('/designacoes/devolver-todas'),
  /** Devolve { quantidade }. */
  excluirAbertas: () => api.delete('/designacoes/abertas'),
  excluir: designacaoId => api.delete(`/designacoes/${id(designacaoId)}`),
  /** regioes: [{ territorio_id, x, y, w, h }] (porcentagem da imagem). */
  salvarMapa: regioes => api.put('/designacoes/mapa', { regioes }),
};

// ------------------------------------------------------------------ Gerenciamento (logado)
export const gerenciamentoService = {
  /**
   * { territorios, quadras, responsaveis (todos),
   *   trabalhos: [{ id, territorio_id, quadra_id, responsavel_id, designacao_id, territorio_nome, quadra_nome,
   *                 responsavel_nome, responsavel_cor, data, observacao, created_at }],
   *   ultimo_reset: 'AAAA-MM-DDTHH:mm:ss...' | null,
   *   enderecos: [{ quadra_id, status, is_bloqueado }] }
   */
  painel: () => api.get('/gerenciamento'),
  /** itens: [{ quadra_id, responsavel_id, data: 'AAAA-MM-DD' }]. Repetidos são ignorados. Devolve { quantidade }. */
  registrarTrabalhos: itens => api.post('/gerenciamento/trabalhos', { itens }),
  excluirTrabalho: trabalhoId => api.delete(`/gerenciamento/trabalhos/${id(trabalhoId)}`),
};

export const responsaveisService = {
  /** dia_semana: null = grupo; 0 (domingo) a 6 (sábado) = dia de saída. cor: '#RRGGBB'. Devolve { id }. */
  criar: ({ nome, dia_semana = null, cor, ativo = true }) => api.post('/responsaveis', { nome, dia_semana, cor, ativo }),
  atualizar: (responsavelId, { nome, dia_semana = null, cor, ativo = true }) =>
    api.put(`/responsaveis/${id(responsavelId)}`, { nome, dia_semana, cor, ativo }),
  excluir: responsavelId => api.delete(`/responsaveis/${id(responsavelId)}`),
};

// ------------------------------------------------------------------ Ciclos (logado)
export const ciclosService = {
  /** [{ id, nome, data_inicio, data_reset, total_casas, total_falados, total_cartas, total_nao_falados, total_bloqueados, observacao }] */
  listar: () => api.get('/ciclos'),
  /** Linhas da view casas_nunca_faladas (até 500, das que mais passam ciclos sem falar). */
  estatisticasCasas: () => api.get('/ciclos/estatisticas-casas'),
  /** [{ territorio_nome, quadra_nome, rua, numero, status, falado }] */
  naoFaladas: cicloId => api.get(`/ciclos/${id(cicloId)}/nao-faladas`),
  /** Admin. Guarda a foto e zera falado/cartas (bloqueios ficam). Devolve { ciclo, casas_zeradas }. */
  encerrar: () => api.post('/ciclos/encerrar'),
};

// ------------------------------------------------------------------ Usuários (admin)
export const usuariosService = {
  /** [{ id, nome, login, tipo, created_at }] — nunca traz senha. */
  listar: () => api.get('/usuarios'),
  /** Devolve { id }. Senha com no mínimo 8 caracteres. */
  criar: ({ nome, login, senha, tipo }) => api.post('/usuarios', { nome, login, senha, tipo }),
  /** senha vazia/nula mantém a atual. */
  atualizar: (usuarioId, { nome, login, tipo, senha = null }) =>
    api.put(`/usuarios/${id(usuarioId)}`, { nome, login, tipo, senha: senha || null }),
  excluir: usuarioId => api.delete(`/usuarios/${id(usuarioId)}`),
};

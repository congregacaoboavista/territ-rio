// Cliente HTTP da API. Toda tela fala com o servidor por aqui (via os módulos
// de cada recurso), nunca com fetch direto.
//
// - O login é um cookie HttpOnly que o navegador manda sozinho: o JavaScript
//   nunca vê nem guarda senha ou token.
// - Erros chegam no formato ProblemDetails ({ detail, codigo, errors }) e viram
//   um ErroApi com uma mensagem pronta para mostrar ao usuário.

const BASE = '/api';

export class ErroApi extends Error {
  constructor(mensagem, { status = 0, codigo = null, campos = null } = {}) {
    super(mensagem);
    this.name = 'ErroApi';
    this.status = status;
    this.codigo = codigo;
    this.campos = campos;
  }
}

// A sessão expirou ou foi encerrada: quem cuida da sessão (SessaoProvider)
// registra aqui o que fazer, normalmente limpar o usuário e ir para o login.
let aoPerderSessao = null;
export function definirAoPerderSessao(funcao) {
  aoPerderSessao = funcao;
}

function mensagemDoErro(problema, status) {
  if (problema?.errors) {
    const [campo, mensagens] = Object.entries(problema.errors)[0] ?? [];
    if (campo && mensagens?.length) return `${problema.detail ?? 'Dados inválidos.'} (${campo}: ${mensagens[0]})`;
  }
  if (problema?.detail) return problema.detail;
  if (status === 429) return 'Muitas tentativas. Aguarde um pouco e tente de novo.';
  if (status >= 500) return 'O servidor teve um problema. Tente de novo em instantes.';
  return 'Não foi possível concluir a operação.';
}

async function requisitar(metodo, caminho, corpo, { signal } = {}) {
  let resposta;
  try {
    resposta = await fetch(BASE + caminho, {
      method: metodo,
      credentials: 'same-origin',
      headers: corpo === undefined ? { Accept: 'application/json' } : { Accept: 'application/json', 'Content-Type': 'application/json' },
      body: corpo === undefined ? undefined : JSON.stringify(corpo),
      signal,
    });
  } catch (erro) {
    if (erro?.name === 'AbortError') throw erro;
    throw new ErroApi('Sem conexão com o servidor. Confira a internet e tente de novo.', { codigo: 'SEM_CONEXAO' });
  }

  if (resposta.status === 204) return null;

  const ehJson = (resposta.headers.get('content-type') ?? '').includes('json');
  const dados = ehJson ? await resposta.json().catch(() => null) : null;
  if (resposta.ok) return dados;

  const codigo = dados?.codigo ?? null;
  if (resposta.status === 401 && codigo === 'SESSAO_NECESSARIA') aoPerderSessao?.();

  throw new ErroApi(mensagemDoErro(dados, resposta.status), {
    status: resposta.status,
    codigo,
    campos: dados?.errors ?? null,
  });
}

export const api = {
  get: (caminho, opcoes) => requisitar('GET', caminho, undefined, opcoes),
  post: (caminho, corpo, opcoes) => requisitar('POST', caminho, corpo, opcoes),
  put: (caminho, corpo, opcoes) => requisitar('PUT', caminho, corpo, opcoes),
  delete: (caminho, opcoes) => requisitar('DELETE', caminho, undefined, opcoes),
};

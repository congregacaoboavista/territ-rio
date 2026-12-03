import { createContext, useContext } from 'react';

export const SessaoContext = createContext(null);

/**
 * Usuário logado neste navegador e ações de sessão.
 * { usuario: { id, nome, login, tipo } | null, carregando, logado, ehAdmin,
 *   entrar(login, senha), criarPrimeiroAdmin({ nome, login, senha }), sair(), recarregar() }
 */
export function useSessao() {
  const sessao = useContext(SessaoContext);
  if (!sessao) throw new Error('useSessao precisa estar dentro de <SessaoProvider>.');
  return sessao;
}

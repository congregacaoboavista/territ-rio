// ============================================================================
//  AUTENTICAÇÃO — camada fina sobre o Supabase Auth
//
//  O login deixou de ser "uma marca no navegador": agora quem confere senha e
//  mantém a sessão é o Supabase Auth, e o papel (admin/assistente) vem da
//  tabela "perfis". É esse papel que as telas usam para mostrar/esconder
//  botões — mas quem REALMENTE barra uma ação é a RLS do banco.
// ============================================================================

import { supabase } from './supabase';

// As contas são internas (não há caixa de e-mail). A pessoa digita só o
// usuário (ex: "rafael") e completamos com este domínio por trás, para formar
// o e-mail que o Supabase Auth espera. Ao criar o usuário no painel do
// Supabase, use este mesmo padrão: rafael@territorios.local
export const DOMINIO_LOGIN = 'territorios.local';

export type Papel = 'admin' | 'assistente';

/** Monta o e-mail interno a partir do que a pessoa digitou (usuário ou e-mail). */
export function emailDeLogin(usuario: string): string {
  const u = usuario.trim().toLowerCase();
  return u.includes('@') ? u : `${u}@${DOMINIO_LOGIN}`;
}

/**
 * Lê a sessão atual e devolve o papel do usuário logado, ou null se não houver
 * ninguém logado (publicador anônimo).
 */
export async function obterPapel(): Promise<Papel | null> {
  const { data: { session } } = await supabase.auth.getSession();
  if (!session?.user) return null;

  const { data } = await supabase
    .from('perfis')
    .select('tipo')
    .eq('id', session.user.id)
    .maybeSingle();

  return (data?.tipo as Papel) ?? 'assistente';
}

/** Encerra a sessão. */
export async function sair(): Promise<void> {
  await supabase.auth.signOut();
}

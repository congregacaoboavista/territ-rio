"use client";

import { useState, useEffect } from 'react';
import { supabase } from '@/lib/supabase';
import { UserCog, Shield, Info } from 'lucide-react';

// ----------------------------------------------------------------------------
//  CONTAS DE ACESSO (somente leitura)
//
//  A criação, edição e remoção de usuários passou a ser feita no PAINEL DO
//  SUPABASE (Authentication → Users), e não mais aqui. Motivo: criar usuário
//  pelo site exigiria expor uma chave poderosa no navegador — justamente a
//  falha que estamos fechando. Esta tela agora só LISTA quem tem acesso e qual
//  o papel; nenhuma senha é exibida (o Supabase guarda as senhas com hash).
//
//  Para promover alguém a administrador, rode no SQL Editor:
//    update public.perfis set tipo = 'admin'
//      where id = (select id from auth.users where email = 'fulano@territorios.local');
// ----------------------------------------------------------------------------

type Perfil = { id: string; nome: string | null; tipo: 'admin' | 'assistente' };

export default function GerenciarUsuarios() {
  const [perfis, setPerfis] = useState<Perfil[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    (async () => {
      const { data } = await supabase.from('perfis').select('id, nome, tipo').order('nome');
      if (data) setPerfis(data as Perfil[]);
      setLoading(false);
    })();
  }, []);

  if (loading) {
    return <div className="p-8 text-center text-gray-500">Carregando usuários...</div>;
  }

  return (
    <div className="bg-white rounded-3xl p-6 sm:p-8 shadow-sm border border-gray-100">
      <div className="flex items-center gap-3 mb-6">
        <div className="p-3 bg-indigo-50 text-indigo-500 rounded-xl">
          <UserCog size={24} />
        </div>
        <div>
          <h2 className="text-xl font-bold text-slate-800">Contas de Acesso</h2>
          <p className="text-xs text-gray-500 font-medium">Quem pode entrar no sistema e com qual papel</p>
        </div>
      </div>

      <div className="flex items-start gap-3 bg-amber-50 border border-amber-100 rounded-2xl p-4 mb-6">
        <Info size={18} className="text-amber-500 mt-0.5 shrink-0" />
        <p className="text-sm text-amber-800 leading-snug">
          Para <strong>criar, editar ou remover</strong> um usuário, use o painel do Supabase
          em <strong>Authentication → Users</strong>. Por segurança, isso não é mais feito pelo site.
        </p>
      </div>

      <div className="grid gap-3">
        {perfis.length === 0 && (
          <p className="text-sm text-gray-400 text-center py-6">Nenhum usuário cadastrado ainda.</p>
        )}
        {perfis.map(p => (
          <div key={p.id} className="flex items-center justify-between p-4 border border-gray-100 rounded-2xl bg-gray-50">
            <div className="flex items-center gap-4">
              <div className="w-10 h-10 rounded-full bg-indigo-100 text-indigo-600 flex items-center justify-center font-bold tracking-tighter">
                {(p.nome ?? '?').substring(0, 2).toUpperCase()}
              </div>
              <div>
                <p className="font-bold text-slate-800 text-[15px] flex items-center gap-2">
                  {p.nome ?? 'Sem nome'}
                  <span className={`text-[9px] uppercase px-2 tracking-wider py-0.5 rounded-full font-bold ${p.tipo === 'admin' ? 'bg-red-100 text-red-600' : 'bg-blue-100 text-blue-600'}`}>
                    {p.tipo === 'admin' ? 'Admin' : 'Assistente'}
                  </span>
                </p>
                <p className="text-xs text-gray-500 flex items-center gap-1 mt-0.5">
                  <Shield size={12} className="text-indigo-400" /> Acesso {p.tipo === 'admin' ? 'total' : 'de assistente'}
                </p>
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

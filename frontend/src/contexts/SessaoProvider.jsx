import { useCallback, useEffect, useMemo, useState } from 'react';
import { SessaoContext } from './sessao';
import { definirAoPerderSessao } from '@/services/api';
import { authService } from '@/services/recursos';

// A sessão mora num cookie HttpOnly que só o servidor lê. Aqui guardamos apenas
// quem está logado, perguntando à API (GET /api/auth/eu) ao abrir o site.
export default function SessaoProvider({ children }) {
  const [usuario, setUsuario] = useState(null);
  const [carregando, setCarregando] = useState(true);

  const recarregar = useCallback(
    () =>
      authService
        .sessao()
        .then(sessao => setUsuario(sessao.autenticado ? sessao.usuario : null))
        .catch(() => setUsuario(null))
        .finally(() => setCarregando(false)),
    [],
  );

  useEffect(() => {
    let ativo = true;
    authService
      .sessao()
      .then(sessao => ativo && setUsuario(sessao.autenticado ? sessao.usuario : null))
      .catch(() => ativo && setUsuario(null))
      .finally(() => ativo && setCarregando(false));
    return () => {
      ativo = false;
    };
  }, []);

  // Qualquer chamada que receba "sessão necessária" desloga a tela na hora.
  useEffect(() => {
    definirAoPerderSessao(() => setUsuario(null));
    return () => definirAoPerderSessao(null);
  }, []);

  const entrar = useCallback(async (login, senha) => {
    const logado = await authService.entrar(login, senha);
    setUsuario(logado);
    return logado;
  }, []);

  const criarPrimeiroAdmin = useCallback(async dados => {
    const criado = await authService.criarPrimeiroAdmin(dados);
    setUsuario(criado);
    return criado;
  }, []);

  const sair = useCallback(async () => {
    try {
      await authService.sair();
    } finally {
      setUsuario(null);
    }
  }, []);

  const valor = useMemo(
    () => ({
      usuario,
      carregando,
      logado: usuario !== null,
      ehAdmin: usuario?.tipo === 'admin',
      entrar,
      criarPrimeiroAdmin,
      sair,
      recarregar,
    }),
    [usuario, carregando, entrar, criarPrimeiroAdmin, sair, recarregar],
  );

  return <SessaoContext.Provider value={valor}>{children}</SessaoContext.Provider>;
}

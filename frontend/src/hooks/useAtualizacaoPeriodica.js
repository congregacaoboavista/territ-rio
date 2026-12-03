import { useEffect, useRef } from 'react';

// Chama `atualizar` a cada `intervaloMs` enquanto a aba estiver visível, e uma
// vez assim que o usuário volta para a aba. Substitui o "tempo real" do Supabase:
// duas pessoas na mesma quadra veem as marcações uma da outra em poucos segundos.
export function useAtualizacaoPeriodica(atualizar, intervaloMs = 5000, ativo = true) {
  const ultimaFuncao = useRef(atualizar);

  useEffect(() => {
    ultimaFuncao.current = atualizar;
  }, [atualizar]);

  useEffect(() => {
    if (!ativo) return undefined;

    let temporizador = null;
    const iniciar = () => {
      if (temporizador === null && document.visibilityState === 'visible') {
        temporizador = setInterval(() => ultimaFuncao.current(), intervaloMs);
      }
    };
    const parar = () => {
      if (temporizador !== null) {
        clearInterval(temporizador);
        temporizador = null;
      }
    };
    const aoMudarVisibilidade = () => {
      if (document.visibilityState === 'visible') {
        ultimaFuncao.current();
        iniciar();
      } else {
        parar();
      }
    };

    iniciar();
    document.addEventListener('visibilitychange', aoMudarVisibilidade);
    return () => {
      parar();
      document.removeEventListener('visibilitychange', aoMudarVisibilidade);
    };
  }, [intervaloMs, ativo]);
}

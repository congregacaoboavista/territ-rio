import { useEffect, useEffectEvent, useId, useRef } from 'react';
import { X } from 'lucide-react';

// Num toque duplo, o 2º toque cai num botão da janela que o 1º acabou de abrir
// (ex.: confirmar "Não visitar" sem ler). Toques nesse intervalo são ignorados.
const TEMPO_PARA_ARMAR_MS = 600;

// Janela por cima da tela: sobe de baixo no celular e fica no centro no computador.
// Fecha com Esc, com o X ou tocando fora.
export function Janela({ titulo, subtitulo, onFechar, children }) {
  const tituloId = useId();
  const fecharComEsc = useEffectEvent(() => onFechar());
  const abertaEm = useRef(0);

  useEffect(() => {
    abertaEm.current = performance.now();
    const aoTeclar = e => {
      if (e.key === 'Escape') fecharComEsc();
    };
    document.addEventListener('keydown', aoTeclar);
    return () => document.removeEventListener('keydown', aoTeclar);
  }, []);

  // Fase de captura: barra o toque antes de chegar a qualquer botão ou ao fundo.
  const ignorarToqueApressado = e => {
    if (performance.now() - abertaEm.current < TEMPO_PARA_ARMAR_MS) {
      e.preventDefault();
      e.stopPropagation();
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-slate-900/40 backdrop-blur-sm sm:p-4"
      onClickCapture={ignorarToqueApressado}
      onClick={onFechar}
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby={tituloId}
        onClick={e => e.stopPropagation()}
        className="bg-white w-full sm:max-w-sm rounded-t-3xl sm:rounded-3xl shadow-2xl animate-surgir pb-[env(safe-area-inset-bottom)]"
      >
        <div className="flex justify-between items-start gap-3 p-6 pb-4">
          <div className="min-w-0">
            <h3 id={tituloId} className="font-bold text-lg text-slate-800 break-words">{titulo}</h3>
            {subtitulo && <p className="text-xs text-gray-500 mt-0.5">{subtitulo}</p>}
          </div>
          <button
            type="button"
            onClick={onFechar}
            aria-label="Fechar"
            className="w-8 h-8 flex-shrink-0 flex items-center justify-center rounded-full bg-gray-100 text-gray-500 hover:bg-gray-200 transition focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-gray-300"
          >
            <X size={18} />
          </button>
        </div>
        {children}
      </div>
    </div>
  );
}

const botao =
  'w-full rounded-xl px-4 py-3 font-bold transition active:scale-[0.98] focus-visible:outline-none focus-visible:ring-4';

const TONS = {
  marca: 'bg-marca hover:bg-marca-escura text-white shadow-sm shadow-marca/20 focus-visible:ring-marca/30',
  perigo: 'bg-red-600 hover:bg-red-700 text-white shadow-sm shadow-red-600/20 focus-visible:ring-red-300',
};

// Pergunta com Cancelar/Confirmar. Sem onConfirmar vira um aviso com o botão "Entendi".
// O foco começa no botão que não muda nada, para um Enter sem querer não confirmar.
export function JanelaConfirmacao({
  titulo,
  subtitulo,
  children,
  textoConfirmar = 'Confirmar',
  textoCancelar = 'Cancelar',
  tom = 'marca',
  onConfirmar,
  onFechar,
}) {
  // Dois toques seguidos não confirmam duas vezes.
  const confirmado = useRef(false);
  const confirmar = () => {
    if (confirmado.current) return;
    confirmado.current = true;
    onConfirmar();
  };

  return (
    <Janela titulo={titulo} subtitulo={subtitulo} onFechar={onFechar}>
      {children && <div className="px-6 text-base text-slate-600 leading-relaxed">{children}</div>}
      <div className="p-6 pt-5 grid grid-cols-2 gap-2">
        {onConfirmar ? (
          <>
            <button
              type="button"
              autoFocus
              onClick={onFechar}
              className={`${botao} bg-gray-100 hover:bg-gray-200 text-slate-700 focus-visible:ring-gray-300`}
            >
              {textoCancelar}
            </button>
            <button type="button" onClick={confirmar} className={`${botao} ${TONS[tom]}`}>
              {textoConfirmar}
            </button>
          </>
        ) : (
          <button type="button" autoFocus onClick={onFechar} className={`${botao} col-span-2 ${TONS.marca}`}>
            Entendi
          </button>
        )}
      </div>
    </Janela>
  );
}

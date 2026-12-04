import { Link } from 'react-router';
import { ArrowRight, Pencil } from 'lucide-react';

const corDoProgresso = progresso => {
  if (progresso < 20) return '#f97316'; // laranja
  if (progresso < 75) return '#3b82f6'; // azul
  return '#22c55e'; // verde
};

// Anel com a porcentagem concluída.
function AnelProgresso({ progresso }) {
  return (
    <div className="relative w-20 h-20 flex items-center justify-center mb-4">
      <svg className="w-full h-full -rotate-90" aria-hidden="true">
        <circle cx="40" cy="40" r="34" stroke="#f1f5f9" strokeWidth="6" fill="none" />
        <circle
          cx="40" cy="40" r="34" stroke={corDoProgresso(progresso)} strokeWidth="6" fill="none"
          strokeDasharray="213" strokeDashoffset={213 - (213 * progresso) / 100}
          strokeLinecap="round"
          className="transition-[stroke-dashoffset] duration-700 ease-out"
        />
      </svg>
      <span className="absolute font-bold text-lg text-slate-800">{progresso}%</span>
    </div>
  );
}

// Cartão de território ou de quadra: o cartão inteiro é o link.
// No modo edição uma camada âmbar por cima abre a janela de edição.
export default function CartaoProgresso({ titulo, subtitulo, progresso, to, detalhe, acao, editando, onEditar, rotuloEditar }) {
  return (
    <div className="relative">
      <Link
        to={to}
        tabIndex={editando ? -1 : undefined}
        className="group h-full flex flex-col items-center bg-white rounded-3xl p-4 sm:p-5 border border-gray-100 shadow-cartao transition duration-200 hover:-translate-y-0.5 hover:border-gray-200 hover:shadow-cartao-alto active:translate-y-0 active:scale-[0.99] focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-marca/20"
      >
        <h2 className="font-bold text-slate-800 uppercase text-center mb-1">{titulo}</h2>
        <p className="text-[10px] text-gray-400 mb-4 uppercase tracking-wider">{subtitulo}</p>

        <AnelProgresso progresso={progresso} />
        <p className="text-[10px] text-gray-400 mb-4 uppercase tracking-wider">Concluído</p>

        <div className="mt-auto w-full border-t border-gray-100 pt-3 flex flex-col items-center gap-2">
          {detalhe}
          <span className="inline-flex items-center gap-1 whitespace-nowrap rounded-full bg-marca/5 text-marca px-2.5 py-1.5 text-[10px] font-bold uppercase transition-colors group-hover:bg-marca group-hover:text-white">
            {acao} <ArrowRight size={14} />
          </span>
        </div>
      </Link>

      {editando && (
        <button
          type="button"
          onClick={onEditar}
          className="absolute inset-0 z-20 rounded-3xl ring-2 ring-amber-300 bg-amber-50/20 flex items-start justify-end p-4"
          title={rotuloEditar}
          aria-label={rotuloEditar}
        >
          <Pencil size={15} className="text-amber-600" />
        </button>
      )}
    </div>
  );
}

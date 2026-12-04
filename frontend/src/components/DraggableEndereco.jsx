import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import { Ban, Check, Mail, MessageCircle, Pencil } from 'lucide-react';

// Uma casa na grade da quadra.
// Fora do modo edição: tocar marca a casa (desmarcar só o administrador).
// No modo edição: aparece a alça de arrastar e tocar abre a janela da casa.
export default function DraggableEndereco({ end, onClick, isBloqueado, taVazio, bgStatus, formatData, editando }) {
  const {
    attributes,
    listeners,
    setNodeRef,
    transform,
    transition,
    isDragging,
  } = useSortable({ id: end.id, disabled: !editando });

  const style = {
    transform: CSS.Transform.toString(transform),
    transition,
    zIndex: isDragging ? 10 : 1,
    opacity: isDragging ? 0.8 : 1,
  };

  const marcada = !taVazio && !isBloqueado;
  const cartas = String(end.status).toLowerCase() === 'cartas';

  let caixa = 'bg-white border-slate-800';
  if (isBloqueado) caixa = 'bg-gray-100 border-gray-300';
  else if (marcada) caixa = 'bg-marca border-marca';

  return (
    <div
      ref={setNodeRef}
      style={style}
      className={`
        w-full text-left flex items-stretch min-h-[48px] relative
        ${bgStatus} transition-colors
        border-b border-gray-100
        [&:nth-child(odd)]:border-r
        [&:nth-last-child(-n+2)]:border-b-0
      `}
    >
      {/* Alça de arrastar */}
      {editando && (
        <div
          {...attributes}
          {...listeners}
          className="absolute left-0 top-0 bottom-0 w-8 flex items-center justify-center cursor-grab active:cursor-grabbing hover:bg-black/5 touch-none"
          title="Arrastar"
        >
          <div className="w-1 h-5 flex flex-col justify-between gap-1">
            <div className="w-full h-1 bg-gray-300 rounded"></div>
            <div className="w-full h-1 bg-gray-300 rounded"></div>
            <div className="w-full h-1 bg-gray-300 rounded"></div>
          </div>
        </div>
      )}

      <button
        type="button"
        onClick={() => onClick(end)}
        className={`flex items-center gap-2.5 w-full p-3 transition active:bg-black/[0.03] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-marca/40 ${editando ? 'ml-6' : ''}`}
      >
        {/* Lado esquerdo: ícone + caixa */}
        <div className="flex items-center gap-2 flex-shrink-0 w-14 justify-end">
          {marcada && (cartas ? (
            <Mail size={16} className="text-blue-600" aria-label="Carta" />
          ) : (
            <MessageCircle size={16} className="text-green-600" aria-label="Falado" />
          ))}
          {isBloqueado && <Ban size={15} className="text-red-500" aria-label="Não visitar" />}

          <div className={`w-8 h-8 rounded-lg flex items-center justify-center border-[3px] flex-shrink-0 transition-colors ${caixa}`}>
            {marcada && <Check size={20} strokeWidth={4} className="text-white" />}
          </div>
        </div>

        {/* Lado direito: número e data */}
        <div className="flex items-center gap-2 flex-wrap flex-1 min-w-0">
          <span className={`text-xl font-bold leading-none break-all ${isBloqueado ? 'line-through text-gray-500' : 'text-slate-800'}`}>
            {end.numero}
          </span>
          {marcada && end.data_visita && (
            <span className="text-xs text-gray-500 font-medium leading-none">
              ({formatData(end.data_visita)})
            </span>
          )}
          {isBloqueado && (
            <span className="text-xs text-gray-400 leading-none">Não Visitar</span>
          )}
          {editando && (
            <Pencil size={13} className="ml-auto text-amber-600 flex-shrink-0" />
          )}
        </div>
      </button>
    </div>
  );
}

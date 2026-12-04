import { Link } from 'react-router';
import { ChevronLeft, LogOut, Settings } from 'lucide-react';

// Botões do topo das telas públicas (início, território e quadra).

const TONS = {
  marca: 'text-marca bg-marca/10 hover:bg-marca/15 focus-visible:ring-marca/25',
  neutro: 'text-gray-500 bg-gray-100 hover:bg-gray-200 hover:text-gray-700 focus-visible:ring-gray-300',
  perigo: 'text-red-500 bg-red-50 hover:bg-red-100 focus-visible:ring-red-200',
  edicao: 'text-amber-700 bg-amber-100 hover:bg-amber-200 focus-visible:ring-amber-300',
};

const redondo =
  'inline-flex items-center justify-center w-10 h-10 flex-shrink-0 rounded-full transition active:scale-95 focus-visible:outline-none focus-visible:ring-4';

// Botão redondo só com ícone. Com `to` vira link.
export function BotaoRedondo({ to, onClick, title, tom = 'marca', children, className = '' }) {
  const classes = `${redondo} ${TONS[tom]} ${className}`;
  if (to) {
    return (
      <Link to={to} title={title} aria-label={title} className={classes}>
        {children}
      </Link>
    );
  }
  return (
    <button type="button" onClick={onClick} title={title} aria-label={title} className={classes}>
      {children}
    </button>
  );
}

const voltar =
  'inline-flex items-center gap-0.5 bg-marca hover:bg-marca-escura text-white pl-2 pr-3.5 py-1.5 rounded-lg text-sm font-medium shadow-sm shadow-marca/20 transition active:scale-95 focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-marca/30';

// "Voltar" com seta. Com `to` vira link; sem, chama onClick.
export function BotaoVoltar({ to, onClick, className = '' }) {
  const conteudo = (
    <>
      <ChevronLeft size={18} />
      Voltar
    </>
  );
  if (to) {
    return (
      <Link to={to} className={`${voltar} ${className}`}>
        {conteudo}
      </Link>
    );
  }
  return (
    <button type="button" onClick={onClick} className={`${voltar} ${className}`}>
      {conteudo}
    </button>
  );
}

// Canto direito do topo: "Admin" e sair (logado) ou a engrenagem do login.
// O className traz a posição e o display (ex.: "flex" ou "hidden sm:flex").
export function AcoesConta({ logado, onSair, className = '' }) {
  return (
    <div className={`items-center gap-2 ${className}`}>
      {logado ? (
        <>
          <Link
            to="/admin"
            title="Painel de Administração"
            className="h-10 inline-flex items-center px-4 rounded-full text-sm font-bold text-marca bg-marca/10 hover:bg-marca/15 transition active:scale-95 focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-marca/25"
          >
            Admin
          </Link>
          <BotaoRedondo onClick={onSair} title="Sair" tom="perigo">
            <LogOut size={18} />
          </BotaoRedondo>
        </>
      ) : (
        <BotaoRedondo to="/login" title="Acesso Admin" tom="neutro">
          <Settings size={20} />
        </BotaoRedondo>
      )}
    </div>
  );
}

import { useState } from 'react';
import { Eye, EyeOff } from 'lucide-react';

// Campo de senha com o botão de olho para ver o que está sendo digitado.
// O botão é type="button" para não enviar o formulário.
export default function CampoSenha({ value, onChange, placeholder, autoComplete }) {
  const [visivel, setVisivel] = useState(false);

  return (
    <div className="relative">
      <input
        type={visivel ? 'text' : 'password'}
        placeholder={placeholder}
        autoComplete={autoComplete}
        value={value}
        onChange={onChange}
        className="w-full bg-gray-50 border border-gray-200 rounded-xl pl-4 pr-12 py-3 [&::-ms-reveal]:hidden outline-none focus:border-marca focus:ring-4 focus:ring-marca/10 focus:bg-white transition text-slate-700"
      />
      <button
        type="button"
        onClick={() => setVisivel(v => !v)}
        aria-label={visivel ? 'Ocultar senha' : 'Mostrar senha'}
        aria-pressed={visivel}
        title={visivel ? 'Ocultar senha' : 'Mostrar senha'}
        className="absolute right-1.5 top-1/2 -translate-y-1/2 w-10 h-10 flex items-center justify-center rounded-lg text-gray-400 hover:text-marca hover:bg-marca/5 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-marca/40 transition-colors"
      >
        {visivel ? <EyeOff size={20} /> : <Eye size={20} />}
      </button>
    </div>
  );
}

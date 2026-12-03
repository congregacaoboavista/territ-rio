import { useState, useEffect } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router';
import { Lock, UserPlus } from 'lucide-react';
import { useSessao } from '@/contexts/sessao';
import { authService } from '@/services/recursos';
import Carregando from '@/components/Carregando';

// O servidor exige no mínimo 8 caracteres na senha do administrador.
const SENHA_MINIMA = 8;

export default function Login() {
  const navigate = useNavigate();
  const local = useLocation();
  const { logado, carregando, entrar, criarPrimeiroAdmin } = useSessao();
  const [usuario, setUsuario] = useState('');
  const [senha, setSenha] = useState('');
  const [loading, setLoading] = useState(false);
  // Banco sem nenhum usuário = sistema recém-instalado numa congregação nova.
  // Nesse caso a tela vira "criar o primeiro administrador".
  const [primeiroAcesso, setPrimeiroAcesso] = useState(false);
  const [nome, setNome] = useState('');

  // Para onde ir depois de entrar: a tela protegida que mandou para cá, ou o painel.
  const destino = local.state?.voltarPara ?? '/admin';

  useEffect(() => {
    let ativo = true;
    authService
      .situacao()
      .then(situacao => {
        if (ativo && situacao?.primeiro_acesso) setPrimeiroAcesso(true);
      })
      .catch(() => {
        // Sem resposta do servidor a tela continua no login normal.
      });
    return () => {
      ativo = false;
    };
  }, []);

  const irParaDestino = () => navigate(destino, { replace: true });

  const handleCriarAdmin = async e => {
    e.preventDefault();
    if (!nome.trim() || !usuario.trim() || !senha) return alert('Preencha todos os campos!');
    if (senha.length < SENHA_MINIMA) return alert(`A senha precisa ter no mínimo ${SENHA_MINIMA} caracteres.`);

    setLoading(true);
    try {
      // O servidor confere de novo na hora de gravar: se alguém já criou, não cria outro.
      await criarPrimeiroAdmin({ nome: nome.trim(), login: usuario.toLowerCase().trim(), senha });
      irParaDestino();
    } catch (erro) {
      if (erro?.codigo === 'PRIMEIRO_ACESSO_JA_FEITO') {
        setPrimeiroAcesso(false);
        alert('O administrador já foi criado. Faça login.');
      } else {
        alert('Erro ao criar o administrador: ' + erro.message);
      }
    } finally {
      setLoading(false);
    }
  };

  const handleLogin = async e => {
    e.preventDefault();
    if (!usuario || !senha) return;

    setLoading(true);
    try {
      // A senha é conferida só no servidor, que devolve o cookie de sessão.
      await entrar(usuario.toLowerCase().trim(), senha);
      irParaDestino();
    } catch (erro) {
      alert(erro.message);
    } finally {
      setLoading(false);
    }
  };

  if (carregando) return <Carregando />;

  // Já está logado: vai direto para o painel.
  if (logado) return <Navigate to={destino} replace />;

  if (primeiroAcesso) {
    return (
      <main className="min-h-screen bg-gray-50 flex items-center justify-center p-4">
        <div className="bg-white rounded-3xl w-full max-w-sm p-8 shadow-sm border border-gray-100 flex flex-col items-center">
          <div className="w-16 h-16 bg-[#0A4D3C]/10 text-[#0A4D3C] rounded-full flex items-center justify-center mb-6">
            <UserPlus size={32} />
          </div>
          <h1 className="text-2xl font-bold text-slate-800 mb-2">Primeiro acesso</h1>
          <p className="text-gray-500 text-sm text-center mb-8">O sistema ainda não tem nenhum usuário. Crie o administrador principal para começar.</p>

          <form onSubmit={handleCriarAdmin} className="w-full flex flex-col gap-3">
            <input
              type="text"
              placeholder="Seu nome"
              value={nome}
              onChange={e => setNome(e.target.value)}
              className="w-full bg-gray-50 border border-gray-200 rounded-xl px-4 py-3 outline-none focus:border-[#0A4D3C] transition-colors text-slate-700"
            />
            <input
              type="text"
              placeholder="Usuário (para entrar)"
              autoComplete="username"
              value={usuario}
              onChange={e => setUsuario(e.target.value)}
              className="w-full bg-gray-50 border border-gray-200 rounded-xl px-4 py-3 outline-none focus:border-[#0A4D3C] transition-colors text-slate-700"
            />
            <input
              type="password"
              placeholder={`Senha (mínimo ${SENHA_MINIMA} caracteres)`}
              autoComplete="new-password"
              value={senha}
              onChange={e => setSenha(e.target.value)}
              className="w-full bg-gray-50 border border-gray-200 rounded-xl px-4 py-3 outline-none focus:border-[#0A4D3C] transition-colors text-slate-700"
            />
            <p className="text-[11px] text-gray-400 -mt-1 ml-1">A senha precisa ter no mínimo {SENHA_MINIMA} caracteres.</p>

            <button
              type="submit"
              disabled={loading}
              className="w-full bg-[#0A4D3C] hover:bg-[#083d2f] text-white font-bold rounded-xl px-4 py-3 transition-colors md:mt-2 shadow-sm disabled:opacity-50"
            >
              {loading ? 'Criando...' : 'Criar administrador'}
            </button>
          </form>
        </div>
      </main>
    );
  }

  return (
    <main className="min-h-screen bg-gray-50 flex items-center justify-center p-4">
      <div className="bg-white rounded-3xl w-full max-w-sm p-8 shadow-sm border border-gray-100 flex flex-col items-center">
        <div className="w-16 h-16 bg-[#0A4D3C]/10 text-[#0A4D3C] rounded-full flex items-center justify-center mb-6">
          <Lock size={32} />
        </div>
        <h1 className="text-2xl font-bold text-slate-800 mb-2">Acesso Restrito</h1>
        <p className="text-gray-500 text-sm text-center mb-8">Faça login para gerenciar o sistema e realizar os bloqueios.</p>

        <form onSubmit={handleLogin} className="w-full flex flex-col gap-3">
          <input
            type="text"
            placeholder="Usuário"
            autoComplete="username"
            value={usuario}
            onChange={e => setUsuario(e.target.value)}
            className="w-full bg-gray-50 border border-gray-200 rounded-xl px-4 py-3 outline-none focus:border-[#0A4D3C] transition-colors text-slate-700"
          />
          <input
            type="password"
            placeholder="Senha de acesso"
            autoComplete="current-password"
            value={senha}
            onChange={e => setSenha(e.target.value)}
            className="w-full bg-gray-50 border border-gray-200 rounded-xl px-4 py-3 outline-none focus:border-[#0A4D3C] transition-colors text-slate-700"
          />

          <button
            type="submit"
            disabled={loading}
            className="w-full bg-[#0A4D3C] hover:bg-[#083d2f] text-white font-bold rounded-xl px-4 py-3 transition-colors md:mt-2 shadow-sm disabled:opacity-50"
          >
            {loading ? 'Acessando...' : 'Entrar'}
          </button>
        </form>

        <Link to="/" className="mt-8 text-sm text-gray-400 hover:text-gray-600 font-medium">
          Voltar ao Início
        </Link>
      </div>
    </main>
  );
}

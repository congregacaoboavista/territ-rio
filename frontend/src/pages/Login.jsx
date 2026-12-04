import { useState, useEffect } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router';
import { ChevronLeft, Lock, UserPlus } from 'lucide-react';
import { useSessao } from '@/contexts/sessao';
import { authService } from '@/services/recursos';
import Carregando from '@/components/Carregando';
import CampoSenha from '@/components/CampoSenha';

// O servidor exige no mínimo 8 caracteres na senha do administrador.
const SENHA_MINIMA = 8;

const cartao =
  'bg-white rounded-3xl w-full max-w-sm p-8 border border-gray-100 shadow-[0_1px_2px_rgba(16,24,40,0.04),0_12px_32px_-12px_rgba(16,24,40,0.12)] flex flex-col items-center animate-surgir';
const icone = 'w-16 h-16 bg-marca/10 text-marca rounded-full ring-8 ring-marca/5 flex items-center justify-center mb-6';
const campo =
  'w-full bg-gray-50 border border-gray-200 rounded-xl px-4 py-3 outline-none focus:border-marca focus:ring-4 focus:ring-marca/10 focus:bg-white transition text-slate-700';
const botaoPrincipal =
  'w-full bg-marca hover:bg-marca-escura text-white font-bold rounded-xl px-4 py-3 transition md:mt-2 shadow-sm shadow-marca/20 active:scale-[0.98] disabled:opacity-50 disabled:active:scale-100 focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-marca/30';

// Mensagem de erro dentro do cartão, no lugar da caixinha do navegador.
function MensagemErro({ texto }) {
  if (!texto) return null;
  return (
    <p role="alert" className="text-sm text-red-700 bg-red-50 border border-red-100 rounded-xl px-4 py-2.5">
      {texto}
    </p>
  );
}

export default function Login() {
  const navigate = useNavigate();
  const local = useLocation();
  const { logado, carregando, entrar, criarPrimeiroAdmin } = useSessao();
  const [usuario, setUsuario] = useState('');
  const [senha, setSenha] = useState('');
  const [loading, setLoading] = useState(false);
  const [erro, setErro] = useState('');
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
    setErro('');
    if (!nome.trim() || !usuario.trim() || !senha) return setErro('Preencha todos os campos!');
    if (senha.length < SENHA_MINIMA) return setErro(`A senha precisa ter no mínimo ${SENHA_MINIMA} caracteres.`);

    setLoading(true);
    try {
      // O servidor confere de novo na hora de gravar: se alguém já criou, não cria outro.
      await criarPrimeiroAdmin({ nome: nome.trim(), login: usuario.toLowerCase().trim(), senha });
      irParaDestino();
    } catch (falha) {
      if (falha?.codigo === 'PRIMEIRO_ACESSO_JA_FEITO') {
        setPrimeiroAcesso(false);
        setErro('O administrador já foi criado. Faça login.');
      } else {
        setErro('Erro ao criar o administrador: ' + falha.message);
      }
    } finally {
      setLoading(false);
    }
  };

  const handleLogin = async e => {
    e.preventDefault();
    if (!usuario || !senha) return;

    setErro('');
    setLoading(true);
    try {
      // A senha é conferida só no servidor, que devolve o cookie de sessão.
      await entrar(usuario.toLowerCase().trim(), senha);
      irParaDestino();
    } catch (falha) {
      setErro(falha.message);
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
        <div className={cartao}>
          <div className={icone}>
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
              className={campo}
            />
            <input
              type="text"
              placeholder="Usuário (para entrar)"
              autoComplete="username"
              value={usuario}
              onChange={e => setUsuario(e.target.value)}
              className={campo}
            />
            <CampoSenha
              placeholder={`Senha (mínimo ${SENHA_MINIMA} caracteres)`}
              autoComplete="new-password"
              value={senha}
              onChange={e => setSenha(e.target.value)}
            />
            <p className="text-[11px] text-gray-400 -mt-1 ml-1">A senha precisa ter no mínimo {SENHA_MINIMA} caracteres.</p>
            <MensagemErro texto={erro} />

            <button
              type="submit"
              disabled={loading}
              className={botaoPrincipal}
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
      <div className={cartao}>
        <div className={icone}>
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
            className={campo}
          />
          <CampoSenha
            placeholder="Senha de acesso"
            autoComplete="current-password"
            value={senha}
            onChange={e => setSenha(e.target.value)}
          />
          <MensagemErro texto={erro} />

          <button
            type="submit"
            disabled={loading}
            className={botaoPrincipal}
          >
            {loading ? 'Acessando...' : 'Entrar'}
          </button>
        </form>

        <Link
          to="/"
          className="mt-8 inline-flex items-center gap-1 text-sm text-gray-400 hover:text-gray-600 font-medium rounded-lg px-2 py-1 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-marca/30"
        >
          <ChevronLeft size={16} />
          Voltar ao Início
        </Link>
      </div>
    </main>
  );
}

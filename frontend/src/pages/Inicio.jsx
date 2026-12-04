import { useState, useEffect } from 'react';
import { Link, useNavigate } from 'react-router';
import { Map as MapIcon, Plus } from 'lucide-react';
import MapModal from '@/components/MapModal';
import { AcoesConta, BotaoRedondo } from '@/components/Botoes';
import CartaoProgresso from '@/components/CartaoProgresso';
import { CONGREGACAO } from '@/config/congregacao';
import { BotaoEditar, FaixaEdicao, JanelaEdicao, BotaoSalvar, BotaoPerigo, campoEdicao, rotuloEdicao } from '@/components/ModoEdicao';
import { numeroDoTerritorio } from '@/lib/mapaTerritorios';
import { useSessao } from '@/contexts/sessao';
import { territoriosService } from '@/services/recursos';

// Janelas do modo edição:
//   { tipo: 'territorio', t }  |  { tipo: 'novoTerritorio' }

// Casa concluída: falada, com carta ou bloqueada ("Não visitar").
function casaConcluida(e) {
  const status = String(e.status).toLowerCase();
  const isBloqueado = status === 'bloqueado' || e.is_bloqueado === true;
  return status === 'falado' || status === 'cartas' || isBloqueado;
}

// Converte o resumo da API (territórios > quadras > situação das casas) nos cartões da tela.
function montarTerritorios(dados) {
  return (dados ?? []).map(t => {
    let totalEnderecos = 0;
    let completos = 0;

    t.quadras?.forEach(q => {
      q.enderecos?.forEach(e => {
        totalEnderecos++;
        if (casaConcluida(e)) completos++;
      });
    });

    const progresso = totalEnderecos > 0
      ? Math.round((completos / totalEnderecos) * 100)
      : 0;

    const quadrasNomes = (t.quadras || [])
      .map(q => {
        const match = String(q.nome || '').match(/\d+/);
        return match ? Number(match[0]) : q.nome;
      })
      .sort((a, b) => {
        if (typeof a === 'number' && typeof b === 'number') return a - b;
        return String(a).localeCompare(String(b));
      })
      .join(', ');

    return {
      id: t.id,
      nome: t.nome,
      bairro: t.bairro || CONGREGACAO.bairroPadrao,
      bairroCadastrado: t.bairro,
      totalQuadras: (t.quadras || []).length,
      progresso,
      quadrasNomes,
    };
  });
}

// A API já devolve os territórios em ordem de nome.
const buscarTerritorios = () => territoriosService.listarResumo().then(montarTerritorios);

export default function Inicio() {
  const navigate = useNavigate();
  const { logado, ehAdmin, sair } = useSessao();
  const [territorios, setTerritorios] = useState([]);
  const [loading, setLoading] = useState(true);
  const [isMapOpen, setIsMapOpen] = useState(false);

  // Modo edição (só existe para administrador: ao sair da conta ele desliga sozinho)
  const [modoEdicao, setEditando] = useState(false);
  const editando = ehAdmin && modoEdicao;
  const [janela, setJanela] = useState(null);
  const [txtNome, setTxtNome] = useState('');
  const [txtBairro, setTxtBairro] = useState('');
  const [salvando, setSalvando] = useState(false);

  // Carregamento inicial
  useEffect(() => {
    let ativo = true;
    buscarTerritorios()
      .then(lista => {
        if (ativo) setTerritorios(lista);
      })
      .catch(erro => console.error('Erro ao buscar territórios:', erro))
      .finally(() => {
        if (ativo) setLoading(false);
      });
    return () => {
      ativo = false;
    };
  }, []);

  // Recarrega depois de uma alteração feita no modo edição
  const fetchTerritorios = () =>
    buscarTerritorios()
      .then(setTerritorios)
      .catch(erro => console.error('Erro ao buscar territórios:', erro));

  const handleLogout = async () => {
    setEditando(false);
    try {
      await sair();
    } catch (erro) {
      console.error('Erro ao sair:', erro);
    }
  };

  // ------------------------------------------------------------ modo edição
  const abrirJanela = j => {
    setJanela(j);
    if (j.tipo === 'territorio') {
      setTxtNome(j.t.nome);
      setTxtBairro(j.t.bairroCadastrado ?? '');
    } else {
      // Sugere o próximo número, no mesmo formato dos que já existem
      const maior = Math.max(0, ...territorios.map(t => parseInt(numeroDoTerritorio(t.nome) ?? '0', 10)));
      setTxtNome(`TERRITÓRIO ${String(maior + 1).padStart(2, '0')}`);
      setTxtBairro('');
    }
  };

  const fecharJanela = () => {
    setJanela(null);
    setSalvando(false);
  };

  const salvarTerritorio = async t => {
    const nome = txtNome.trim();
    if (!nome) return;
    setSalvando(true);
    try {
      await territoriosService.atualizar(t.id, { nome, bairro: txtBairro.trim() || null });
    } catch (erro) {
      setSalvando(false);
      return alert(`Não foi possível salvar o território.\n\n${erro.message}`);
    }
    setSalvando(false);
    fecharJanela();
    fetchTerritorios();
  };

  // Só deixa excluir território vazio: com quadras, o risco de apagar
  // casas, marcações e designações sem querer é grande demais.
  const excluirTerritorio = async t => {
    if (!window.confirm(`Excluir o ${t.nome}?`)) return;
    setSalvando(true);
    try {
      await territoriosService.excluir(t.id);
    } catch (erro) {
      setSalvando(false);
      return alert(`Não foi possível excluir o território.\n\n${erro.message}`);
    }
    setSalvando(false);
    fecharJanela();
    fetchTerritorios();
  };

  const criarTerritorio = async () => {
    const nome = txtNome.trim();
    if (!nome) return;
    if (territorios.some(t => t.nome.trim().toLowerCase() === nome.toLowerCase()) &&
        !window.confirm(`Já existe o ${nome}. Criar outro com o mesmo nome?`)) return;
    setSalvando(true);
    let criado;
    try {
      criado = await territoriosService.criar({ nome, bairro: txtBairro.trim() || null });
    } catch (erro) {
      setSalvando(false);
      return alert(`Não foi possível criar o território.\n\n${erro.message ?? ''}`);
    }
    setSalvando(false);
    if (!criado?.id) return alert('Não foi possível criar o território.\n\n');
    // Abre o território novo já editando, para criar as quadras
    navigate(`/territorio/${criado.id}?editar=1`);
  };

  if (loading) {
    return (
      <main className="min-h-screen bg-gray-50 p-4 flex items-center justify-center">
        <p className="text-gray-500 font-medium">Carregando territórios...</p>
      </main>
    );
  }

  return (
    <main className="min-h-screen bg-gray-50 p-4 pb-12 relative">
      <AcoesConta logado={logado} onSair={handleLogout} className="absolute top-6 right-6 z-20 flex" />

      <div className="absolute top-6 left-6 z-10 flex items-center gap-2">
        <BotaoRedondo onClick={() => setIsMapOpen(true)} title="Ver Mapa Geral">
          <MapIcon size={20} />
        </BotaoRedondo>
        {ehAdmin && !editando && <BotaoEditar onClick={() => setEditando(true)} />}
      </div>

      {editando && (
        <div className="max-w-4xl mx-auto sticky top-0 z-40 -mx-4 sm:mx-auto">
          <FaixaEdicao dica="Toque num território para renomear, ou crie um novo no fim da lista." onConcluir={() => setEditando(false)} />
        </div>
      )}

      <header className="text-center pt-14 pb-8 sm:pt-8 px-4 max-w-4xl mx-auto relative">
        <h1 className="text-[22px] sm:text-3xl font-bold text-slate-800 tracking-tight">Territórios {CONGREGACAO.nome}</h1>

        <div className="relative mt-2 flex items-center justify-center">
          <p className="text-gray-500">Escolha o território</p>
        </div>
      </header>

      {/* GRID DE 2 COLUNAS FIXAS (Funciona em mobile e PC) */}
      <div className="grid grid-cols-2 gap-4 max-w-4xl mx-auto">
        {territorios.map(t => (
          <CartaoProgresso
            key={t.id}
            titulo={t.nome}
            subtitulo={t.bairro}
            progresso={t.progresso}
            to={`/territorio/${t.id}`}
            acao="Ver quadras"
            detalhe={t.quadrasNomes && (
              <span className="text-[12px] text-gray-500 font-medium truncate max-w-full px-2" title={t.quadrasNomes}>
                Quadras: {t.quadrasNomes}
              </span>
            )}
            editando={editando}
            onEditar={() => abrirJanela({ tipo: 'territorio', t })}
            rotuloEditar="Editar território"
          />
        ))}

        {editando && (
          <button
            onClick={() => abrirJanela({ tipo: 'novoTerritorio' })}
            className="rounded-3xl border-2 border-dashed border-amber-300 text-amber-800 font-bold min-h-[220px] flex flex-col items-center justify-center gap-2 hover:bg-amber-50"
          >
            <Plus size={28} />
            Novo território
          </button>
        )}
      </div>

      {/* JANELAS DO MODO EDIÇÃO */}
      {janela?.tipo === 'territorio' && (
        <JanelaEdicao titulo={janela.t.nome} subtitulo={janela.t.totalQuadras === 1 ? '1 quadra' : `${janela.t.totalQuadras} quadras`} onFechar={fecharJanela}>
          <div>
            <label className={rotuloEdicao}>Nome do território</label>
            <input className={campoEdicao} value={txtNome} onChange={e => setTxtNome(e.target.value)} autoFocus />
          </div>
          <div>
            <label className={rotuloEdicao}>Bairro</label>
            <input className={campoEdicao} value={txtBairro} onChange={e => setTxtBairro(e.target.value)} placeholder={CONGREGACAO.bairroPadrao} />
          </div>
          <BotaoSalvar onClick={() => salvarTerritorio(janela.t)} disabled={salvando || !txtNome.trim()}>Salvar</BotaoSalvar>
          <Link to={`/territorio/${janela.t.id}?editar=1`}
            className="w-full text-center text-slate-700 bg-gray-100 hover:bg-gray-200 font-bold rounded-xl px-4 py-3 transition-colors">
            Editar quadras
          </Link>
          {janela.t.totalQuadras === 0 ? (
            <BotaoPerigo onClick={() => excluirTerritorio(janela.t)} disabled={salvando}>Excluir território</BotaoPerigo>
          ) : (
            <p className="text-[11px] text-gray-400 text-center">Para excluir o território, exclua as quadras dele antes.</p>
          )}
        </JanelaEdicao>
      )}

      {janela?.tipo === 'novoTerritorio' && (
        <JanelaEdicao titulo="Novo território" onFechar={fecharJanela}>
          <div>
            <label className={rotuloEdicao}>Nome do território</label>
            <input className={campoEdicao} value={txtNome} onChange={e => setTxtNome(e.target.value)} autoFocus />
            <p className="text-[11px] text-gray-400 mt-1.5">Termine com o número (ex: TERRITÓRIO 23) para ele aparecer certo no mapa.</p>
          </div>
          <div>
            <label className={rotuloEdicao}>Bairro</label>
            <input className={campoEdicao} value={txtBairro} onChange={e => setTxtBairro(e.target.value)} placeholder={CONGREGACAO.bairroPadrao} />
          </div>
          <BotaoSalvar onClick={criarTerritorio} disabled={salvando || !txtNome.trim()}>Criar território</BotaoSalvar>
        </JanelaEdicao>
      )}

      {isMapOpen && <MapModal onClose={() => setIsMapOpen(false)} />}
    </main>
  );
}

import { useState, useEffect, useRef } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { UserCheck, Mail, Ban, Map as MapIcon, Pencil, Plus } from 'lucide-react';
import { DndContext, closestCenter, KeyboardSensor, PointerSensor, useSensor, useSensors } from '@dnd-kit/core';
import { SortableContext, arrayMove, sortableKeyboardCoordinates, rectSortingStrategy, verticalListSortingStrategy } from '@dnd-kit/sortable';
import DraggableEndereco from '@/components/DraggableEndereco';
import DraggableRua from '@/components/DraggableRua';
import MapModal from '@/components/MapModal';
import { AcoesConta, BotaoRedondo, BotaoVoltar } from '@/components/Botoes';
import { Janela, JanelaConfirmacao } from '@/components/Janela';
import { BotaoEditar, FaixaEdicao, JanelaEdicao, BotaoSalvar, BotaoPerigo, PreviaNumeros, campoEdicao, rotuloEdicao } from '@/components/ModoEdicao';
import { CONGREGACAO } from '@/config/congregacao';
import { useSessao } from '@/contexts/sessao';
import { useAtualizacaoPeriodica } from '@/hooks/useAtualizacaoPeriodica';
import { interpretarNumeros } from '@/lib/numeros';
import { ErroApi } from '@/services/api';
import { enderecosService, quadrasService } from '@/services/recursos';
import { hojeIso } from '@/lib/datas';

// Janelas do modo edição:
//   { tipo: 'casa', end } | { tipo: 'rua', rua } | { tipo: 'addCasas', rua } | { tipo: 'novaRua' } | { tipo: 'quadra' }

const mesmoNumero = (a, b) => String(a).trim().toLowerCase() === String(b).trim().toLowerCase();

// Casa sem marcação (status 'livre').
const isVazioOuLivre = status => {
  if (!status) return true;
  return String(status).toLowerCase() === 'livre';
};

// Casa "Não visitar".
const casaBloqueada = end => String(end.status).toLowerCase() === 'bloqueado' || end.is_bloqueado === true;

const contaMarcadas = ends => ends.filter(e => !isVazioOuLivre(e.status) && String(e.status).toLowerCase() !== 'bloqueado').length;

// Troca uma casa dentro das ruas agrupadas, sem mexer no resto.
const trocarCasa = (ruas, enderecoId, alterar) =>
  ruas.map(r => (r.enderecos.some(e => e.id === enderecoId)
    ? { ...r, enderecos: r.enderecos.map(e => (e.id === enderecoId ? alterar(e) : e)) }
    : r));

// Nome da rua como está gravado (o grupo mostra "Sem Rua" quando ela está em branco).
const nomeGravadoDaRua = grupo => grupo.enderecos[0]?.rua ?? grupo.rua;

// Converte a resposta da API (quadra + território + casas) no que a tela usa.
function montarQuadra(data) {
  const quadra = {
    id: data.id,
    nome: data.nome,
    territorio_nome: data.territorio?.nome,
    territorio_bairro: data.territorio?.bairro,
    territorio_id: data.territorio_id,
  };

  // Agrupa os endereços por nome da rua
  const agrupados = {};

  // Vem na ordem do banco (ordem_rua, ordem, número)
  const sortedEnderecos = data.enderecos || [];

  sortedEnderecos.forEach(e => {
    const rua = e.rua || 'Sem Rua';
    if (!agrupados[rua]) agrupados[rua] = [];
    agrupados[rua].push(e);
  });

  // Converte para Array de Ruas
  const ruasArray = Object.keys(agrupados).map(rua => {
    const ordem_rua = agrupados[rua].find(e => e.ordem_rua && e.ordem_rua !== 0)?.ordem_rua || 0;
    return {
      rua,
      ordem_rua,
      enderecos: agrupados[rua],
    };
  });

  // Ordena as ruas entre si
  ruasArray.sort((a, b) => {
    if (a.ordem_rua !== 0 || b.ordem_rua !== 0) {
      return a.ordem_rua - b.ordem_rua;
    }
    return a.rua.localeCompare(b.rua);
  });

  // Ordena os endereços dentro de cada rua
  ruasArray.forEach(r => {
    r.enderecos.sort((a, b) => {
      // Se tiver ordem definida no BD, ela tem prioridade absoluta
      if (a.ordem !== undefined && b.ordem !== undefined && (a.ordem !== 0 || b.ordem !== 0)) {
        return (a.ordem || 0) - (b.ordem || 0);
      }

      // Se não tiver ordem, cai no sort normal (por número/SN)
      const numA = String(a.numero || '').toLowerCase().trim();
      const numB = String(b.numero || '').toLowerCase().trim();

      const isSnA = numA === 'sn' || numA === 's/n' || numA === 's.n' || numA === '';
      const isSnB = numB === 'sn' || numB === 's/n' || numB === 's.n' || numB === '';

      if (isSnA && !isSnB) return 1;
      if (!isSnA && isSnB) return -1;

      const matchA = numA.match(/\d+/);
      const matchB = numB.match(/\d+/);

      const intA = matchA ? parseInt(matchA[0], 10) : 0;
      const intB = matchB ? parseInt(matchB[0], 10) : 0;

      if (intA !== intB) return intA - intB;
      return numA.localeCompare(numB);
    });
  });

  return { quadra, ruas: ruasArray };
}

const formatData = dateString => {
  if (!dateString) return '';
  const [year, month, day] = dateString.split('-');
  // Padrão visual do dev: "19/04/26"
  return `${day}/${month}/${year?.substring(2)}`;
};

// Como cada marcação aparece na janela de desmarcar.
const ROTULO_STATUS = { falado: 'Falei nessa casa', cartas: 'Coloquei uma carta' };

const nomeDaRua = end => end.rua || 'Sem Rua';

const botaoAcao =
  'group flex flex-col items-center justify-start p-3 rounded-2xl border border-gray-200 bg-white shadow-cartao active:scale-95 transition focus-visible:outline-none focus-visible:ring-4';

export default function Quadra() {
  const { id } = useParams();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { logado, ehAdmin, sair } = useSessao();

  const [quadra, setQuadra] = useState(null);
  const [ruasAgrupadas, setRuasAgrupadas] = useState([]);
  // Id da quadra já carregada: enquanto for diferente do da URL, mostra "Carregando"
  const [idCarregado, setIdCarregado] = useState(null);
  const loading = idCarregado !== id;
  const [isMapOpen, setIsMapOpen] = useState(false);

  // Estados do Modal
  const [modalAberto, setModalAberto] = useState(false);
  const [enderecoSelecionado, setEnderecoSelecionado] = useState(null);
  // Janela de confirmação/aviso da marcação:
  //   { tipo: 'desmarcar', end } | { tipo: 'bloquear', end } | { tipo: 'aviso', titulo, subtitulo, mensagem }
  const [dialogo, setDialogo] = useState(null);
  // Num toque duplo, o segundo toque cai na casa que estava embaixo da janela
  // que acabou de fechar. Toques nas casas logo depois de fechar são ignorados.
  const fechouJanelaEm = useRef(0);
  const marcarFechamento = () => {
    fechouJanelaEm.current = Date.now();
  };
  const fecharDialogo = () => {
    marcarFechamento();
    setDialogo(null);
  };

  // Modo edição. Vindo de "nova quadra" ou "editar ruas e casas" (?editar=1),
  // o administrador já entra editando. Ao sair da conta desliga sozinho.
  const [modoEdicao, setEditando] = useState(null);
  const editando = ehAdmin && (modoEdicao ?? searchParams.get('editar') === '1');
  const [janela, setJanela] = useState(null);
  const [txtNome, setTxtNome] = useState('');
  const [txtNumeros, setTxtNumeros] = useState('');
  const [salvando, setSalvando] = useState(false);

  // Controle da atualização automática (substitui o tempo real do Supabase):
  // - versaoLocal muda a cada alteração feita nesta tela; uma busca que começou
  //   antes dela traz dados velhos e é descartada;
  // - pendentes conta as gravações ainda no ar (a busca automática espera);
  // - arrastando evita trocar a lista no meio de um arraste.
  const versaoLocal = useRef(0);
  const pendentes = useRef(0);
  const arrastando = useRef(false);

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 5 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates })
  );

  // Carregamento inicial (e ao trocar de quadra)
  useEffect(() => {
    if (!id) return undefined;
    let ativo = true;
    versaoLocal.current++; // descarta buscas da quadra anterior que ainda estejam no ar
    quadrasService
      .obter(id)
      .then(data => {
        if (!ativo) return;
        const r = montarQuadra(data);
        setQuadra(r.quadra);
        setRuasAgrupadas(r.ruas);
      })
      .catch(erro => console.error('Erro ao buscar quadra:', erro))
      .finally(() => {
        if (ativo) setIdCarregado(id);
      });
    return () => {
      ativo = false;
    };
  }, [id]);

  // Busca a quadra de novo sem mostrar "Carregando".
  const fetchQuadraEEnderecos = () => {
    if (!id) return Promise.resolve();
    const versao = versaoLocal.current;
    return quadrasService
      .obter(id)
      .then(data => {
        // Houve alteração nesta tela enquanto a busca corria: a resposta já é velha
        if (versao !== versaoLocal.current) return;
        const r = montarQuadra(data);
        setQuadra(r.quadra);
        setRuasAgrupadas(r.ruas);
      })
      .catch(erro => console.error('Erro ao buscar quadra:', erro));
  };

  // A cada 5 s (com a aba visível) mostra o que outras pessoas marcaram.
  // Fica parada com uma janela de edição aberta, durante um arraste e
  // enquanto uma gravação desta tela não termina.
  useAtualizacaoPeriodica(() => {
    if (arrastando.current || pendentes.current > 0) return;
    fetchQuadraEEnderecos();
  }, 5000, janela === null);

  // Roda uma gravação na API avisando a atualização automática.
  // Devolve { dados, erro, versao } em vez de lançar o erro.
  const executarGravacao = async acao => {
    const versao = ++versaoLocal.current;
    pendentes.current++;
    try {
      return { dados: await acao(), erro: null, versao };
    } catch (erro) {
      return { dados: null, erro, versao };
    } finally {
      pendentes.current--;
    }
  };

  const handleLogout = async () => {
    setEditando(false);
    try {
      await sair();
    } catch (erro) {
      console.error('Erro ao sair:', erro);
    }
  };

  const handleEnderecoClick = endereco => {
    if (Date.now() - fechouJanelaEm.current < 600) return;

    // Se for "Não Visitar" ou estiver bloqueado
    const subtitulo = `Nº ${endereco.numero} · ${nomeDaRua(endereco)}`;
    if (casaBloqueada(endereco)) {
      setDialogo({ tipo: 'aviso', titulo: 'Não visitar', subtitulo, mensagem: 'Este endereço está bloqueado (Não Visitar).' });
      return;
    }

    // Se já estiver marcado, só o administrador pode desmarcar.
    // Antes qualquer um desmarcava, e marcações certas eram apagadas por engano.
    if (!isVazioOuLivre(endereco.status)) {
      if (!ehAdmin) {
        setDialogo({
          tipo: 'aviso',
          titulo: 'Casa já marcada',
          subtitulo,
          mensagem: 'Esta casa já foi marcada. Se foi por engano, avise o responsável pelo território.',
        });
        return;
      }
      setDialogo({ tipo: 'desmarcar', end: endereco });
      return;
    }

    // Se estiver livre, abre o modal de ações
    setEnderecoSelecionado(endereco);
    setModalAberto(true);
  };

  const atualizarStatusNoBanco = async (enderecoId, novoStatus) => {
    // Data de hoje para o caso de marcação (o servidor devolve a data oficial)
    const hoje = novoStatus === 'livre' ? null : hojeIso();

    // Atualiza na tela imediatamente pra UX ficar rápida
    setRuasAgrupadas(prev => trocarCasa(prev, enderecoId, e => ({ ...e, status: novoStatus, data_visita: hoje })));

    marcarFechamento();
    setModalAberto(false);
    setEnderecoSelecionado(null);

    // Envia para a API. Sem login só dá para marcar casa livre: casa já marcada
    // por outra pessoa (403) ou bloqueada (409) volta com a mensagem do servidor.
    const { dados, erro, versao } = await executarGravacao(() => enderecosService.alterarStatus(enderecoId, novoStatus));

    if (erro) {
      console.error('Erro ao salvar endereço:', erro);
      setModalAberto(false); // o aviso não fica empilhado com outra janela
      setDialogo({
        tipo: 'aviso',
        titulo: 'Não foi possível salvar',
        mensagem: erro instanceof ErroApi ? erro.message : 'Houve um erro ao tentar salvar.',
      });
      fetchQuadraEEnderecos(); // Recarrega caso falhe
      return;
    }

    // Guarda a casa como o servidor gravou (se nada mudou na tela nesse meio tempo)
    if (dados && versao === versaoLocal.current) {
      setRuasAgrupadas(prev => trocarCasa(prev, enderecoId, e => ({ ...e, ...dados })));
    }
  };

  // ------------------------------------------------------------ modo edição
  const abrirJanela = j => {
    setJanela(j);
    setTxtNumeros('');
    if (j.tipo === 'casa') setTxtNome(j.end.numero ?? '');
    else if (j.tipo === 'rua') setTxtNome(j.rua);
    else if (j.tipo === 'quadra') setTxtNome(quadra?.nome ?? '');
    else setTxtNome('');
  };

  const fecharJanela = () => {
    setJanela(null);
    setSalvando(false);
  };

  // Roda a gravação, avisa se der erro e recarrega a quadra se der certo.
  const gravar = async (acao, erro) => {
    setSalvando(true);
    const resultado = await executarGravacao(acao);
    setSalvando(false);
    if (resultado.erro) {
      alert(`${erro}\n\n${resultado.erro.message}`);
      return;
    }
    fecharJanela();
    fetchQuadraEEnderecos();
  };

  const grupoDaRua = rua => ruasAgrupadas.find(r => r.rua === rua);

  // Casa ---------------------------------------------------------------------
  const salvarNumeroCasa = end => {
    const novo = txtNome.trim();
    if (!novo || novo === end.numero) return fecharJanela();
    const repetida = grupoDaRua(end.rua || 'Sem Rua')?.enderecos.some(e => e.id !== end.id && mesmoNumero(e.numero, novo));
    if (repetida && !window.confirm(`Já existe o número ${novo} nesta rua. Salvar mesmo assim?`)) return;
    // Só o número muda: a marcação da casa continua.
    gravar(() => enderecosService.editar(end.id, { rua: end.rua, numero: novo }), 'Não foi possível salvar o número.');
  };

  const alternarBloqueio = (end, bloqueada) => {
    if (bloqueada) {
      gravar(() => enderecosService.liberar(end.id), 'Não foi possível desbloquear.');
    } else {
      if (!window.confirm(`Marcar o número ${end.numero} como "Não visitar"?`)) return;
      gravar(() => enderecosService.bloquear(end.id), 'Não foi possível bloquear.');
    }
  };

  const excluirCasa = end => {
    const marcada = !isVazioOuLivre(end.status) && String(end.status).toLowerCase() !== 'bloqueado';
    const aviso = marcada ? '\n\nEla está marcada; a marcação também será apagada.' : '';
    if (!window.confirm(`Excluir o número ${end.numero} da ${end.rua}?${aviso}`)) return;
    gravar(() => enderecosService.excluir(end.id), 'Não foi possível excluir a casa.');
  };

  // Rua ----------------------------------------------------------------------
  const renomearRua = antiga => {
    const nova = txtNome.trim();
    if (!nova || nova === antiga) return fecharJanela();
    if (grupoDaRua(nova) && !window.confirm(`Já existe a rua "${nova}" nesta quadra. As casas das duas vão ficar juntas numa rua só. Continuar?`)) return;
    gravar(() => quadrasService.renomearRua(quadra.id, antiga, nova), 'Não foi possível renomear a rua.');
  };

  const excluirRua = rua => {
    const ends = grupoDaRua(rua)?.enderecos ?? [];
    const marcadas = contaMarcadas(ends);
    const aviso = marcadas === 1 ? '\n\n1 delas está marcada; a marcação também será apagada.'
      : marcadas > 1 ? `\n\n${marcadas} delas estão marcadas; as marcações também serão apagadas.` : '';
    if (!window.confirm(`Excluir a rua "${rua}" e as ${ends.length} casas dela?${aviso}`)) return;
    gravar(() => quadrasService.excluirRua(quadra.id, rua), 'Não foi possível excluir a rua.');
  };

  // Números digitados -> só os que ainda não existem na rua
  const previaCasas = rua => {
    const { numeros, erro } = interpretarNumeros(txtNumeros);
    const existentes = grupoDaRua(rua)?.enderecos ?? [];
    const novos = numeros.filter(n => !existentes.some(e => mesmoNumero(e.numero, n)));
    const repetidos = numeros.filter(n => !novos.includes(n));
    return { novos, repetidos, erro };
  };

  // O servidor calcula a ordem: as casas novas entram no fim da rua, e uma
  // rua nova entra no fim da quadra.
  const adicionarCasas = rua => {
    const { novos } = previaCasas(rua);
    if (novos.length === 0) return;
    gravar(() => quadrasService.adicionarCasas(quadra.id, rua, novos), 'Não foi possível adicionar as casas.');
  };

  // Quadra -------------------------------------------------------------------
  const renomearQuadra = () => {
    const novo = txtNome.trim();
    if (!novo || novo === quadra?.nome) return fecharJanela();
    gravar(() => quadrasService.renomear(quadra.id, novo), 'Não foi possível renomear a quadra.');
  };

  // Grava a nova ordem em segundo plano. Se falhar, avisa e volta a ordem do servidor.
  const salvarOrdem = async (acao, mensagem) => {
    const { erro } = await executarGravacao(acao);
    if (erro) {
      console.error(mensagem, erro);
      alert(`Não foi possível salvar a nova ordem.\n\n${erro.message}`);
      fetchQuadraEEnderecos();
    }
  };

  const handleDragEnd = event => {
    arrastando.current = false;
    const { active, over } = event;
    if (!over || active.id === over.id) return;

    const activeId = String(active.id);
    const overId = String(over.id);

    // Se estiver arrastando uma RUA inteira
    if (activeId.startsWith('rua-') && overId.startsWith('rua-')) {
      const oldIndex = ruasAgrupadas.findIndex(r => `rua-${r.rua}` === activeId);
      const newIndex = ruasAgrupadas.findIndex(r => `rua-${r.rua}` === overId);
      if (oldIndex === -1 || newIndex === -1) return;
      const newArray = arrayMove(ruasAgrupadas, oldIndex, newIndex);
      setRuasAgrupadas(newArray);

      // Salva a ordem de todas as ruas numa chamada só
      salvarOrdem(
        () => quadrasService.reordenarRuas(quadra.id, newArray.map(nomeGravadoDaRua)),
        'Erro ao salvar ordem das ruas'
      );
      return;
    }

    // Se estiver arrastando um ENDEREÇO dentro da rua
    // (acha a rua que contém este endereço; o arraste é só dentro da mesma rua)
    const ruaIndex = ruasAgrupadas.findIndex(r => r.enderecos.some(e => String(e.id) === activeId));
    if (ruaIndex === -1) return;

    const enderecos = ruasAgrupadas[ruaIndex].enderecos;
    const oldIndex = enderecos.findIndex(x => String(x.id) === activeId);
    const newIndex = enderecos.findIndex(x => String(x.id) === overId);
    if (oldIndex === -1 || newIndex === -1) return;

    const newArray = arrayMove(enderecos, oldIndex, newIndex);
    setRuasAgrupadas(prev => prev.map((r, i) => (i === ruaIndex ? { ...r, enderecos: newArray } : r)));

    // Salva a ordem das casas da rua numa chamada só
    salvarOrdem(
      () => quadrasService.reordenarCasas(quadra.id, newArray.map(end => end.id)),
      'Erro ao salvar ordem dos endereços'
    );
  };

  if (loading) {
    return (
      <main className="min-h-screen bg-gray-50 flex items-center justify-center p-4">
        <p className="text-gray-500 font-medium">Carregando endereços...</p>
      </main>
    );
  }

  // Dados das janelas do modo edição
  const casaJanelaBloqueada = janela?.tipo === 'casa' && casaBloqueada(janela.end);
  // Rua das janelas "Adicionar casas" (a rua tocada) e "Nova rua" (a digitada)
  const ruaDaPrevia = janela?.tipo === 'addCasas' ? janela.rua : txtNome.trim();
  const previa = janela?.tipo === 'addCasas' || janela?.tipo === 'novaRua'
    ? previaCasas(ruaDaPrevia)
    : { novos: [], repetidos: [], erro: undefined };

  return (
    <main className="min-h-screen bg-gray-50 sm:p-4 relative">
      <AcoesConta logado={logado} onSair={handleLogout} className="absolute top-6 right-6 z-20 hidden sm:flex" />

      {editando && (
        <div className="max-w-4xl mx-auto sticky top-0 z-40 sm:top-4">
          <FaixaEdicao dica="Toque numa casa, numa rua ou no nome da quadra para alterar." onConcluir={() => setEditando(false)} />
        </div>
      )}

      <div className="bg-white min-h-screen sm:min-h-[calc(100vh-2rem)] max-w-4xl mx-auto rounded-t-3xl sm:rounded-3xl p-6 shadow-sm relative">

        {/* CABEÇALHO PADRONIZADO */}
        <header className="text-center pb-6 pt-2 px-1 relative">
          <div className="absolute left-0 top-0 flex items-center gap-2">
            <BotaoRedondo onClick={() => setIsMapOpen(true)} title="Ver Mapa Geral">
              <MapIcon size={20} />
            </BotaoRedondo>
            {ehAdmin && !editando && <BotaoEditar onClick={() => setEditando(true)} />}
          </div>

          {editando ? (
            <button onClick={() => abrirJanela({ tipo: 'quadra' })} className="inline-flex items-center gap-2 text-[22px] sm:text-3xl font-bold text-slate-800 tracking-tight uppercase">
              {quadra?.nome}
              <Pencil size={18} className="text-amber-600" />
            </button>
          ) : (
            <h1 className="text-[22px] sm:text-3xl font-bold text-slate-800 tracking-tight uppercase">
              {quadra?.nome}
            </h1>
          )}

          <div className="relative mt-2 flex items-center justify-center">
            <p className="text-gray-500 text-[13px] sm:text-sm">
               {quadra?.territorio_nome} - {quadra?.territorio_bairro || CONGREGACAO.bairroPadrao}
            </p>
            {quadra?.territorio_id ? (
              <BotaoVoltar to={`/territorio/${quadra.territorio_id}`} className="absolute right-0" />
            ) : (
              <BotaoVoltar onClick={() => navigate(-1)} className="absolute right-0" />
            )}
          </div>
        </header>

        <p className="font-mono text-gray-500 tracking-tight text-sm mb-6 border-b border-gray-100 pb-6">
          Marque somente as casas que você<br/>conseguiu falar.
        </p>

        {/* LISTAGEM DE ENDEREÇOS AGRUPADOS */}
        <div className="w-full">
          <DndContext
            sensors={sensors}
            collisionDetection={closestCenter}
            onDragStart={() => { arrastando.current = true; }}
            onDragCancel={() => { arrastando.current = false; }}
            onDragEnd={handleDragEnd}
          >
            <SortableContext items={ruasAgrupadas.map(r => `rua-${r.rua}`)} strategy={verticalListSortingStrategy}>
              {ruasAgrupadas.map(ruaGroup => (
                <DraggableRua
                  key={ruaGroup.rua}
                  rua={ruaGroup.rua}
                  editando={editando}
                  onEditar={() => abrirJanela({ tipo: 'rua', rua: ruaGroup.rua })}
                >
                  <SortableContext items={ruaGroup.enderecos.map(e => e.id)} strategy={rectSortingStrategy}>
                    <div className="grid grid-cols-2">
                      {ruaGroup.enderecos.map(end => {
                        const taVazio = isVazioOuLivre(end.status);
                        const isBloqueado = casaBloqueada(end);

                        let bgStatus;
                        if (isBloqueado) bgStatus = 'bg-red-50/60 hover:bg-red-100/50';
                        else if (!taVazio) {
                          if (String(end.status).toLowerCase() === 'cartas') bgStatus = 'bg-blue-50/60 hover:bg-blue-100/50';
                          else bgStatus = 'bg-green-50/60 hover:bg-green-100/50';
                        } else bgStatus = 'bg-white hover:bg-slate-50';

                        return (
                          <DraggableEndereco
                            key={end.id}
                            end={end}
                            onClick={editando ? e => abrirJanela({ tipo: 'casa', end: e }) : handleEnderecoClick}
                            isBloqueado={isBloqueado}
                            taVazio={taVazio}
                            bgStatus={bgStatus}
                            formatData={formatData}
                            editando={editando}
                          />
                        );
                      })}
                    </div>
                  </SortableContext>
                  {editando && (
                    <button
                      onClick={() => abrirJanela({ tipo: 'addCasas', rua: ruaGroup.rua })}
                      className="w-full border-t border-dashed border-amber-300 bg-amber-50/50 text-amber-800 font-bold text-sm py-3 flex items-center justify-center gap-1.5 hover:bg-amber-50"
                    >
                      <Plus size={16} /> Casas nesta rua
                    </button>
                  )}
                </DraggableRua>
              ))}
            </SortableContext>
          </DndContext>

          {ruasAgrupadas.length === 0 && !editando && (
            <p className="text-center text-gray-400 py-8">Nenhuma casa cadastrada nesta quadra.</p>
          )}

          {editando && (
            <button
              onClick={() => abrirJanela({ tipo: 'novaRua' })}
              className="w-full rounded-xl border-2 border-dashed border-amber-300 text-amber-800 font-bold py-4 flex items-center justify-center gap-2 hover:bg-amber-50"
            >
              <Plus size={18} /> Nova rua
            </button>
          )}
        </div>

        {/* JANELA DE MARCAR */}
        {modalAberto && enderecoSelecionado && (
          <Janela
            titulo={`Nº ${enderecoSelecionado.numero}`}
            subtitulo={nomeDaRua(enderecoSelecionado)}
            onFechar={() => {
              marcarFechamento();
              setModalAberto(false);
            }}
          >
            <div className="px-5 pb-6 grid grid-cols-3 gap-3">
              <button
                type="button"
                onClick={() => atualizarStatusNoBanco(enderecoSelecionado.id, 'falado')}
                className={`${botaoAcao} hover:border-green-300 hover:bg-green-50 focus-visible:ring-green-200`}
              >
                <div className="w-12 h-12 rounded-full bg-green-50 ring-1 ring-green-100 flex items-center justify-center text-green-600 mb-2 transition-colors group-hover:bg-green-100">
                  <UserCheck size={22} />
                </div>
                <span className="text-[10px] font-bold text-center text-slate-700 leading-snug">
                  Falei nessa<br/>casa
                </span>
              </button>

              <button
                type="button"
                onClick={() => atualizarStatusNoBanco(enderecoSelecionado.id, 'cartas')}
                className={`${botaoAcao} hover:border-blue-300 hover:bg-blue-50 focus-visible:ring-blue-200`}
              >
                <div className="w-12 h-12 rounded-full bg-blue-50 ring-1 ring-blue-100 flex items-center justify-center text-blue-600 mb-2 transition-colors group-hover:bg-blue-100">
                  <Mail size={22} />
                </div>
                <span className="text-[10px] font-bold text-center text-slate-700 leading-snug">
                  Coloquei uma<br/>carta
                </span>
              </button>

              <button
                type="button"
                onClick={() => {
                  const end = enderecoSelecionado;
                  setModalAberto(false);
                  setEnderecoSelecionado(null);
                  setDialogo({ tipo: 'bloquear', end });
                }}
                className={`${botaoAcao} hover:border-red-300 hover:bg-red-50 focus-visible:ring-red-200`}
              >
                <div className="w-12 h-12 rounded-full bg-red-50 ring-1 ring-red-100 flex items-center justify-center text-red-500 mb-2 transition-colors group-hover:bg-red-100">
                  <Ban size={22} />
                </div>
                <span className="text-[10px] font-bold text-center text-slate-700 leading-snug">
                  Não<br/>visitar
                </span>
              </button>
            </div>
          </Janela>
        )}

        {/* CONFIRMAÇÕES E AVISOS DA MARCAÇÃO */}
        {dialogo?.tipo === 'aviso' && (
          <JanelaConfirmacao titulo={dialogo.titulo} subtitulo={dialogo.subtitulo} onFechar={fecharDialogo}>
            {dialogo.mensagem}
          </JanelaConfirmacao>
        )}

        {dialogo?.tipo === 'desmarcar' && (
          <JanelaConfirmacao
            titulo={`Desmarcar a casa ${dialogo.end.numero}?`}
            subtitulo={nomeDaRua(dialogo.end)}
            textoConfirmar="Desmarcar"
            tom="perigo"
            onConfirmar={() => {
              const enderecoId = dialogo.end.id;
              setDialogo(null);
              atualizarStatusNoBanco(enderecoId, 'livre');
            }}
            onFechar={fecharDialogo}
          >
            {ROTULO_STATUS[String(dialogo.end.status).toLowerCase()] ? (
              <>
                Ela está marcada como{' '}
                <strong className="text-slate-800">&ldquo;{ROTULO_STATUS[String(dialogo.end.status).toLowerCase()]}&rdquo;</strong>
                {dialogo.end.data_visita && <> em {formatData(dialogo.end.data_visita)}</>}.
              </>
            ) : (
              'Ela está marcada.'
            )}
          </JanelaConfirmacao>
        )}

        {dialogo?.tipo === 'bloquear' && (
          <JanelaConfirmacao
            titulo={`Marcar a casa ${dialogo.end.numero} como Não visitar?`}
            subtitulo={nomeDaRua(dialogo.end)}
            textoConfirmar="Não visitar"
            tom="perigo"
            onConfirmar={() => {
              const enderecoId = dialogo.end.id;
              setDialogo(null);
              atualizarStatusNoBanco(enderecoId, 'bloqueado');
            }}
            onFechar={fecharDialogo}
          >
            Depois, só a administração consegue desfazer.
          </JanelaConfirmacao>
        )}
      </div>

      {/* JANELAS DO MODO EDIÇÃO */}
      {janela?.tipo === 'casa' && (
        <JanelaEdicao titulo={`Nº ${janela.end.numero}`} subtitulo={janela.end.rua} onFechar={fecharJanela}>
          <div>
            <label className={rotuloEdicao}>Número</label>
            <input className={campoEdicao} value={txtNome} onChange={e => setTxtNome(e.target.value)}
              onKeyDown={e => e.key === 'Enter' && salvarNumeroCasa(janela.end)} autoFocus />
          </div>
          <BotaoSalvar onClick={() => salvarNumeroCasa(janela.end)} disabled={salvando}>Salvar número</BotaoSalvar>
          <div className="grid grid-cols-2 gap-2">
            <button onClick={() => alternarBloqueio(janela.end, casaJanelaBloqueada)} disabled={salvando}
              className="w-full text-slate-700 bg-gray-100 hover:bg-gray-200 font-bold rounded-xl px-3 py-3 text-sm transition-colors disabled:opacity-40">
              {casaJanelaBloqueada ? 'Desbloquear' : 'Não visitar'}
            </button>
            <BotaoPerigo onClick={() => excluirCasa(janela.end)} disabled={salvando}>Excluir casa</BotaoPerigo>
          </div>
        </JanelaEdicao>
      )}

      {janela?.tipo === 'rua' && (
        <JanelaEdicao titulo={janela.rua} subtitulo={`${grupoDaRua(janela.rua)?.enderecos.length ?? 0} casas`} onFechar={fecharJanela}>
          <div>
            <label className={rotuloEdicao}>Nome da rua</label>
            <input className={campoEdicao} value={txtNome} onChange={e => setTxtNome(e.target.value)}
              onKeyDown={e => e.key === 'Enter' && renomearRua(janela.rua)} autoFocus />
          </div>
          <BotaoSalvar onClick={() => renomearRua(janela.rua)} disabled={salvando}>Salvar nome</BotaoSalvar>
          <BotaoPerigo onClick={() => excluirRua(janela.rua)} disabled={salvando}>Excluir rua inteira</BotaoPerigo>
        </JanelaEdicao>
      )}

      {janela?.tipo === 'addCasas' && (
        <JanelaEdicao titulo="Adicionar casas" subtitulo={janela.rua} onFechar={fecharJanela}>
          <div>
            <label className={rotuloEdicao}>Números</label>
            <input className={campoEdicao} value={txtNumeros} onChange={e => setTxtNumeros(e.target.value)}
              placeholder="Ex: 10, 12, 14  ou  10-30 pares" inputMode="text" autoFocus />
            <p className="text-[11px] text-gray-400 mt-1.5">Separe por vírgula. Use 10-20 para uma sequência e escreva &quot;pares&quot; ou &quot;ímpares&quot; se for só um lado da rua.</p>
          </div>
          <PreviaNumeros numeros={previa.novos} repetidos={previa.repetidos} erro={previa.erro} />
          <BotaoSalvar onClick={() => adicionarCasas(janela.rua)} disabled={salvando || previa.novos.length === 0}>
            {previa.novos.length > 1 ? `Adicionar ${previa.novos.length} casas` : 'Adicionar casa'}
          </BotaoSalvar>
        </JanelaEdicao>
      )}

      {janela?.tipo === 'novaRua' && (
        <JanelaEdicao titulo="Nova rua" subtitulo={quadra?.nome} onFechar={fecharJanela}>
          <div>
            <label className={rotuloEdicao}>Nome da rua</label>
            <input className={campoEdicao} value={txtNome} onChange={e => setTxtNome(e.target.value)} placeholder="Ex: Rua das Flores" autoFocus />
            {ruaDaPrevia && grupoDaRua(ruaDaPrevia) && (
              <p className="text-[11px] text-amber-700 mt-1.5">Essa rua já existe nesta quadra; as casas vão entrar nela.</p>
            )}
          </div>
          <div>
            <label className={rotuloEdicao}>Números</label>
            <input className={campoEdicao} value={txtNumeros} onChange={e => setTxtNumeros(e.target.value)} placeholder="Ex: 10, 12, 14  ou  10-30 pares" />
          </div>
          <PreviaNumeros numeros={previa.novos} repetidos={previa.repetidos} erro={previa.erro} />
          <BotaoSalvar onClick={() => adicionarCasas(ruaDaPrevia)} disabled={salvando || !ruaDaPrevia || previa.novos.length === 0}>
            Criar rua
          </BotaoSalvar>
        </JanelaEdicao>
      )}

      {janela?.tipo === 'quadra' && (
        <JanelaEdicao titulo="Renomear quadra" subtitulo={quadra?.territorio_nome} onFechar={fecharJanela}>
          <div>
            <label className={rotuloEdicao}>Nome da quadra</label>
            <input className={campoEdicao} value={txtNome} onChange={e => setTxtNome(e.target.value)}
              onKeyDown={e => e.key === 'Enter' && renomearQuadra()} autoFocus />
          </div>
          <BotaoSalvar onClick={renomearQuadra} disabled={salvando}>Salvar nome</BotaoSalvar>
        </JanelaEdicao>
      )}

      {isMapOpen && <MapModal onClose={() => setIsMapOpen(false)} />}
    </main>
  );
}

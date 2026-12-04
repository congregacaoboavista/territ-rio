# Refino visual das telas públicas — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Botões, cartões e janelas mais refinados em Início, Território, Quadra e Login, com janela
de confirmação própria para desmarcar e olho para mostrar a senha, sem mudar estilo nem tamanho de letra.

**Architecture:** Só o `frontend/` muda. A cor da marca e uma animação de entrada vão para o `@theme`
do Tailwind 4; peças repetidas viram componentes em `src/components/` e as páginas passam a usá-los.
Regras de quem marca/desmarca continuam como estão (front e API).

**Tech Stack:** React 19, Vite, JavaScript, Tailwind 4, lucide-react, React Router 8.

**Spec:** `docs/superpowers/specs/2026-12-04-refino-visual-telas-publicas-design.md`

## Global Constraints

- Nenhuma classe de **tamanho de letra** (`text-xs`, `text-[10px]`, `text-xl` etc.) muda de valor.
- Cor da marca `#0A4D3C`, hover `#083d2f`; cores do anel: laranja `#f97316` (< 20%), azul `#3b82f6` (< 75%), verde `#22c55e`.
- Textos de interface em pt-BR. Nenhuma dependência nova.
- Painel do administrador (`pages/admin/`, `features/admin/`) e os `confirm`/`alert` do modo edição ficam como estão.
- Só o administrador desmarca (`ehAdmin`); nada muda no backend.
- O `frontend/` não tem executor de testes: cada tarefa se verifica com `npm run lint`, `npm run build`
  e conferência no navegador (Playwright MCP) em 400×860 e 1280×860.
- Commits só quando o responsável pedir.

## Review Focus

1. **Enter/toque acidental na janela de desmarcar** — o foco inicial fica em "Cancelar"; Esc e toque fora fecham sem desmarcar.
2. **Toque duplo em "Desmarcar"/"Não visitar"** — a janela fecha no primeiro toque; sai só uma gravação.
3. **Assistente logado (não admin) toca casa marcada** — vê o aviso, nunca a janela de desmarcar.
4. **Falha ao gravar** (rede, 403 de casa marcada por outra pessoa) — aviso na janela do sistema e a quadra recarrega do servidor.
5. **Números longos ("123-A", "S/N") e nomes de rua longos em 400 px** — sem estourar a célula nem cortar o ícone.
6. **Botão do olho dentro do formulário** — `type="button"`, não envia o login; `autoComplete` do campo preservado.

---

### Task 1: Tema, campo de senha e tela de Login

**Files:**
- Modify: `frontend/src/index.css`
- Create: `frontend/src/components/CampoSenha.jsx`
- Modify: `frontend/src/pages/Login.jsx`

**Interfaces:**
- Produces: classes `bg-marca`, `text-marca`, `border-marca`, `ring-marca`, `bg-marca-escura` (com opacidade, ex. `bg-marca/10`) e `animate-surgir`.
- Produces: `CampoSenha({ value, onChange, placeholder, autoComplete })` — `onChange` recebe o evento do input.

- [ ] **Step 1:** Em `index.css`, novo bloco `@theme` com `--color-marca: #0a4d3c`, `--color-marca-escura: #083d2f`,
  `--animate-surgir: surgir 180ms ease-out` e `@keyframes surgir` (de `opacity:0; translateY(8px) scale(.98)` para o normal).
  Adicionar `@media (prefers-reduced-motion: reduce)` zerando a animação.
- [ ] **Step 2:** `CampoSenha`: input `type={visivel ? 'text' : 'password'}` com o mesmo visual do campo atual e botão
  `type="button"` à direita (`Eye`/`EyeOff`), `aria-label` "Mostrar senha"/"Ocultar senha", `aria-pressed={visivel}`, área de toque ≥ 40 px.
- [ ] **Step 3:** `Login.jsx`: usar `CampoSenha` no login (`current-password`) e no primeiro acesso (`new-password`);
  trocar `#0A4D3C` por `marca`; campos com `focus:ring` da marca; cartão com borda/sombra mais suaves e `animate-surgir`;
  erro do login mostrado em linha (texto vermelho com `role="alert"` acima do botão Entrar) no lugar do `alert`;
  "Voltar ao Início" com ícone `ChevronLeft`.
- [ ] **Step 4:** Verificar: `npm run lint` e `npm run build` sem erros; em `/login`, o olho alterna o texto da senha,
  não envia o formulário e senha errada mostra a mensagem em linha.

### Task 2: Botões do topo, cartões com progresso, Início e Território

**Files:**
- Create: `frontend/src/components/Botoes.jsx`
- Create: `frontend/src/components/CartaoProgresso.jsx`
- Modify: `frontend/src/components/ModoEdicao.jsx`, `frontend/src/pages/Inicio.jsx`, `frontend/src/pages/Territorio.jsx`

**Interfaces:**
- Consumes: classes do tema (Task 1).
- Produces (`Botoes.jsx`):
  - `BotaoRedondo({ to, onClick, title, tom = 'marca' | 'neutro' | 'perigo' | 'edicao', children, className })` — `Link` quando há `to`, senão `button type="button"`; 40×40, `focus-visible:ring`.
  - `BotaoVoltar({ to, onClick })` — "Voltar" com `ChevronLeft`, fundo da marca.
  - `AcoesConta({ logado, onSair, className })` — logado: pílula "Admin" (`/admin`) + `BotaoRedondo tom="perigo"` (sair); deslogado: `BotaoRedondo tom="neutro" to="/login"` (engrenagem).
- Produces (`CartaoProgresso.jsx`): `CartaoProgresso({ titulo, subtitulo, progresso, to, detalhe, acao, editando, onEditar, rotuloEditar })` — anel de progresso interno (cores das Global Constraints), rodapé com `detalhe` e botão-link `acao` com `ArrowRight`; com `editando`, sobreposição âmbar que chama `onEditar`.
- `BotaoEditar` (ModoEdicao) passa a usar `BotaoRedondo tom="edicao"`, mesma assinatura de hoje.

- [ ] **Step 1:** Criar `Botoes.jsx` e `CartaoProgresso.jsx`. O cartão inteiro é o link (`to`), com `hover:-translate-y-0.5`, `active:scale-[.99]`, borda `gray-100` → `gray-200/70` no hover e sombra suave.
- [ ] **Step 2:** `ModoEdicao.jsx`: `BotaoEditar` via `BotaoRedondo`; `#0A4D3C`/`#083d2f` → `marca`/`marca-escura`; `JanelaEdicao` com `animate-surgir` (no lugar de `animate-in …`).
- [ ] **Step 3:** `Inicio.jsx` e `Territorio.jsx`: usar `AcoesConta`, `BotaoRedondo` (mapa), `BotaoVoltar` (Território) e `CartaoProgresso`; remover `getCircleColor` e o SVG duplicados; manter textos e tamanhos de letra ("Quadras: …", "Faltam N casas de M", "VER QUADRAS", "Ver endereços").
- [ ] **Step 4:** Verificar: lint e build; Início e Território em 400 px e 1280 px iguais em estrutura, cartões com o efeito ao tocar; modo edição (admin) ainda abre as janelas ao tocar no cartão.

### Task 3: Quadra — casas, janela de marcar e confirmações

**Files:**
- Create: `frontend/src/components/JanelaConfirmacao.jsx`
- Modify: `frontend/src/components/DraggableEndereco.jsx`, `frontend/src/components/DraggableRua.jsx`, `frontend/src/pages/Quadra.jsx`

**Interfaces:**
- Consumes: `BotaoRedondo`, `BotaoVoltar`, `AcoesConta` (Task 2); `animate-surgir` (Task 1).
- Produces: `JanelaConfirmacao({ titulo, subtitulo, children, textoConfirmar = 'Confirmar', textoCancelar = 'Cancelar', tom = 'marca' | 'perigo', onConfirmar, onFechar })` — sem `onConfirmar` vira aviso com um botão "Entendi"; `role="dialog"`, `aria-modal`, Esc e toque fora chamam `onFechar`, foco inicial em Cancelar (ou Entendi).

- [ ] **Step 1:** Criar `JanelaConfirmacao.jsx` no visual da `JanelaEdicao` (sobe de baixo no celular, centralizada no computador).
- [ ] **Step 2:** `DraggableEndereco.jsx`: emojis → `MessageCircle` (falado, verde), `Mail` (cartas, azul), `Ban` (bloqueado, vermelho);
  caixa 32 px com `rounded-lg` e borda 3 px `slate-800`; marcada = `bg-marca border-marca` com `Check` branco; bloqueada = cinza; número com `break-all` quando longo.
- [ ] **Step 3:** `DraggableRua.jsx`: cabeçalho da rua com borda/sombra suaves e cantos `rounded-2xl`, mantendo `text-lg`.
- [ ] **Step 4:** `Quadra.jsx`: estado `dialogo` = `{ tipo: 'desmarcar', end } | { tipo: 'bloquear', end } | { tipo: 'aviso', titulo, mensagem }`.
  - casa bloqueada → aviso "Não visitar" / "Este endereço está bloqueado (Não Visitar).";
  - casa marcada e não admin → aviso "Casa já marcada" / "Esta casa já foi marcada. Se foi por engano, avise o responsável pelo território.";
  - casa marcada e admin → `desmarcar`: título "Desmarcar a casa {numero}?", subtítulo a rua, texto `Ela está marcada como "Falei nessa casa"` (ou `"Coloquei uma carta"`) e ` em {dd/mm/aa}` quando há data; botão "Desmarcar" `tom="perigo"`;
  - "Não visitar" na janela de marcar → fecha a janela de marcar e abre `bloquear`: "Marcar a casa {numero} como Não visitar?", botão "Não visitar" `tom="perigo"`;
  - erro ao gravar a marcação → aviso "Não foi possível salvar" com a mensagem do servidor (ou "Houve um erro ao tentar salvar.").
  - Confirmar fecha o diálogo **antes** de chamar `atualizarStatusNoBanco`.
- [ ] **Step 5:** `Quadra.jsx`: topo com `AcoesConta`, `BotaoRedondo` (mapa) e `BotaoVoltar`; janela de marcar com `animate-surgir`, botões de ação com borda/sombra suaves e anel colorido no foco (rótulos continuam `text-[10px]`).
- [ ] **Step 6:** Verificar: lint e build; em 400 px: tocar casa livre abre a janela de marcar; sem login, casa marcada mostra o aviso; como admin, a janela de desmarcar abre com foco em Cancelar, Esc fecha sem mudar nada e "Desmarcar" libera a casa uma vez só; "Não visitar" pede confirmação. Ao final, devolver a casa de teste ao estado original.

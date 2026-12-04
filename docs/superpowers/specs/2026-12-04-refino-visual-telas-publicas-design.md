# Refino visual das telas públicas — desenho curto

Data: 04/12/2026 · Aprovado pelo responsável na conversa.

## Por quê

O sistema funciona bem, mas o visual dos botões, cartões e janelas está cru. O pedido é deixá-lo
mais elegante **sem mudar o estilo** e **sem mexer no tamanho das letras**: elas são grandes de
propósito, porque muitos publicadores são idosos.

## Objetivos

1. Botões, cartões e janelas mais refinados nas telas **Início, Território, Quadra e Login**.
2. Desmarcar uma casa já marcada com uma **janela de confirmação própria**, no lugar do
   `window.confirm` do navegador.
3. **Mostrar/ocultar a senha** (ícone de olho) no login e na criação do primeiro administrador.

## Fora do escopo (não fazer)

- **Mudar quem pode desmarcar.** A trava continua: só o administrador desmarca. O publicador
  sem login e o assistente recebem o aviso de sempre (agora numa janela no estilo do sistema).
  Nada muda no backend nem nos testes da API.
- Mudar o **tamanho das letras** (classes `text-*` de tamanho ficam como estão, inclusive os
  rótulos de 10px da janela de marcar, que foram apontados e mantidos).
- O **painel do administrador** (`/admin`, `/admin/cadastro` e as telas de `features/admin/`).
- Os `window.confirm`/`alert` do **modo edição** (só o administrador vê).
- Biblioteca nova de componentes (shadcn, Radix etc.).

## Anti-objetivos (seria falha mesmo funcionando)

- O sistema parecer outro: troca de paleta, de fonte ou de estrutura das telas.
- Perder contraste ou área de toque nas casas da quadra.
- Quebrar marcação, modo edição, arrastar e soltar ou a atualização automática a cada 5 s.

## Abordagens consideradas

| Abordagem | Troca | Decisão |
|---|---|---|
| **Refinar com o Tailwind que já existe**, juntando peças repetidas em componentes | Pouca mudança, mesmo estilo, sem dependência nova | **Escolhida** |
| Biblioteca de componentes (shadcn/Radix) | Muda a cara do sistema e traz dependências | Descartada |
| Só ajustar classes página por página, sem componentes | Rápido, mas mantém a repetição e o visual diverge com o tempo | Descartada |

## O que muda

- **Cor da marca num lugar só:** `#0A4D3C` (e o tom de hover `#083d2f`) viram cores do tema
  Tailwind em `src/index.css` (`@theme`), usadas como `bg-marca`, `text-marca` etc.
- **Cartões** (território e quadra): borda e sombra mais suaves, cantos padronizados, efeito ao
  tocar; o "VER QUADRAS / Ver endereços" vira um botão de rodapé de verdade. O anel de progresso
  vira componente único.
- **Botões do topo:** "< Voltar" vira botão com ícone de seta; botões redondos (mapa, editar,
  configurações, sair) com o mesmo tamanho e foco visível (`focus-visible`).
- **Casas da quadra:** a caixa grande continua; marcada fica com fundo na cor da marca e ✓ branco.
  Os emojis 🗣️ ✉️ ❌ viram ícones do `lucide-react` (aparência igual em todo celular).
- **Janelas:** uma janela de confirmação/aviso reutilizável, usada em:
  - desmarcar (administrador): "Desmarcar a casa N?", com rua, tipo e data da marcação;
  - "Não visitar" na janela de marcar;
  - aviso de casa já marcada (quem não é administrador) e de casa bloqueada.
- **Login:** botão de olho dentro do campo de senha (`Eye`/`EyeOff`), com `aria-label`
  "Mostrar senha"/"Ocultar senha", no login e no primeiro acesso.

## Decisões deixadas para quem constrói

- Valores exatos de sombra, borda e raio, desde que consistentes entre as telas.
- Nome e local dos componentes novos (dentro de `src/components/`).

## Como verificar

- `npm run lint` e `npm run build` no `frontend/`.
- Abrir local (Vite + API) e conferir no celular (400 px) e no computador: Início, Território,
  Quadra (marcar, aviso de casa marcada, desmarcar como admin, "Não visitar"), Login com o olho.

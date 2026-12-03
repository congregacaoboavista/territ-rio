# Arquitetura — Territórios Boa Vista

Sistema de mapas e territórios da congregação: **API .NET 10 em camadas**, **telas em React +
Vite** e **PostgreSQL**. Tudo roda como um único site: a API entrega as telas compiladas
(`wwwroot`) e responde em `/api`.

## Visão geral

```mermaid
flowchart LR
    nav["Navegador<br/>React + Vite (SPA)"]
    db[("PostgreSQL 18")]

    subgraph site["Site ASP.NET Core (um processo)"]
        direction LR
        api["<b>Territorios.Api</b><br/>Controllers · autenticação<br/>middleware · composição"]
        app["<b>Territorios.Application</b><br/>Services por funcionalidade<br/>fluxos e transações"]
        core["<b>Territorios.Core</b><br/>Entidades · Enums · Contratos<br/>Regras de domínio"]
        infra["<b>Territorios.Infrastructure</b><br/>Repositórios Dapper · UnitOfWork<br/>hash de senha"]
        shared["<b>Territorios.Shared</b><br/>Requests · Responses<br/>Resultado · Erros · Constantes"]
    end

    nav -- "fetch /api/... · cookie HttpOnly" --> api
    api --> app --> core
    infra --> core
    api -. "só para registrar (DI)" .-> infra
    api --> shared
    app --> shared
    infra --> db

    classDef camada fill:#1F4247,stroke:#1F4247,color:#E7FFA4
    classDef externo fill:#E7FFA4,stroke:#1F4247,color:#1F4247
    class api,app,core,infra,shared camada
    class nav,db externo
    style site fill:#FFFFFF,stroke:#1F4247,color:#1F4247
```

## Camadas

| Camada | Responsabilidade | O que **não** faz |
|---|---|---|
| **Api** (`backend/src/Territorios.Api`) | Controllers finos (recebem, chamam o service, traduzem o `Resultado` em HTTP). Também cuida de cookie de sessão, políticas de acesso, limite de requisições, cabeçalhos de segurança, CorrelationId, tratamento global de erro (ProblemDetails), `/health` e a entrega das telas (`wwwroot`). | Regra de negócio e SQL. |
| **Application** (`Territorios.Application`) | Um service por funcionalidade (`AuthService`, `TerritorioService`, `QuadraService`, `EnderecoService`, `DesignacaoService`, `GerenciamentoService`, `ResponsavelService`, `CicloService`, `UsuarioService`). Orquestra os fluxos, decide permissões finas (por exemplo, o visitante só marca casa livre) e abre e confirma as transações via `IUnitOfWork`. Também tem `IRelogio`, que dá a data de "hoje" no fuso de Brasília. | Acesso direto ao banco e qualquer coisa de HTTP. |
| **Core** (`Territorios.Core`) | Entidades, enums (`TipoUsuario`, `StatusEndereco`, `TipoResponsavel`), contratos (`I*Repository`, `IUnitOfWork`, `ISenhaHasher`) e regras puras (`RegrasEndereco`, `RegrasCiclo`). | Não depende de nenhuma outra camada. |
| **Infrastructure** (`Territorios.Infrastructure`) | Repositórios Dapper com SQL parametrizado, `UnitOfWork` (transação Npgsql), conversão de enums e `DateOnly` e o `SenhaHasher` (PBKDF2). | Regras de negócio. |
| **Shared** (`Territorios.Shared`) | Contratos de entrada e saída da API (`Requests`, `Responses`, JSON em snake_case), `Resultado`/`Erro`, códigos de erro e constantes de papéis e políticas. | Lógica. |

### Direção das dependências

```
Api ──► Application ──► Core ◄── Infrastructure
 │            │
 └────────────┴──► Shared
Api ··► Infrastructure   (só no Program.cs, para registrar as dependências)
```

Os testes de arquitetura (`backend/tests/Territorios.ArchitectureTests`, com NetArchTest) quebram o
build se alguém inverter essa direção. Eles garantem quatro regras:

- o Core não depende de nada;
- a Application não conhece a Infrastructure;
- os controllers não usam a Infrastructure nem os repositórios;
- os controllers são `sealed` e terminam em `Controller`, e as implementações de service e
  repositório não são públicas.

## Caminho de uma requisição

Exemplo: um publicador, sem login, marca uma casa como "falado".

```mermaid
sequenceDiagram
    autonumber
    participant N as Navegador
    participant C as EnderecosController
    participant S as EnderecoService
    participant R as RegrasEndereco (Core)
    participant B as EnderecoRepository
    participant P as PostgreSQL

    N->>C: PUT /api/enderecos/{id}/status {"status":"falado"}
    Note over C: [AllowAnonymous] + limite "marcacao"<br/>valida o request (DataAnnotations)
    C->>S: AlterarStatusAsync(id, request)
    S->>B: ObterPorIdAsync(id)
    B->>P: select ... where id = @id
    S->>R: AvaliarMudancaStatus (visitante só marca casa livre)
    S->>R: DataDaVisita(falado, hoje em Brasília)
    S->>B: AtualizarStatusAsync(id, status, data)
    B->>P: update enderecos set ...
    S-->>C: Resultado com a casa atualizada
    C-->>N: 200 OK (JSON da casa)
```

Os erros esperados (não encontrado, conflito, proibido, validação) voltam como `Resultado` com
um `Erro`, e não como exceção. A Api os traduz em **ProblemDetails** com um campo `codigo`
(por exemplo `TERRITORIO_JA_DESIGNADO` → 409), e as telas mostram uma mensagem amigável.

## Segurança

**Login e sessão**
- Cookie `territorios.sessao`: `HttpOnly` (o JavaScript não lê), `Secure` em produção,
  `SameSite=Lax`, validade de 24h.
- A API responde 401/403, sem redirecionar.
- A cada requisição, a API confere se o usuário ainda existe e se o papel não mudou. Rebaixar ou
  excluir alguém derruba a sessão na hora.

**Senhas**
- `PasswordHasher` do ASP.NET Identity: PBKDF2-HMAC-SHA512, salt aleatório e 210.000 iterações.
- Nenhuma resposta da API devolve senha ou hash. Um teste de integração garante isso.
- O login dá a mesma resposta para senha errada e para usuário inexistente.

**Quem pode o quê.** A regra fica na API, em toda operação, e não nas telas:

| Quem | Pode |
|---|---|
| Visitante sem login | Ver início, território e quadra. Marcar uma casa **livre**. |
| Assistente | Tudo acima, mais: painel, reativar casa, designações, gerenciamento, responsáveis e relatórios. |
| Admin | Tudo acima, mais: cadastro de território, quadra, rua e casa; reordenar; desmarcar casa; usuários; encerrar ciclo. |

- A política padrão (`FallbackPolicy`) exige login. Cada rota aberta declara `[AllowAnonymous]`
  de propósito.
- Os `[Authorize]` da classe e do método **se somam**. Por isso a classe leva a política mais
  fraca e cada ação de admin declara `Admin`.

**Proteções**
- **Limite de requisições:**
  - login: 10 tentativas a cada 5 minutos por IP;
  - marcação de casa por visitante: 120 por minuto por IP.
- **Cabeçalhos de segurança:** CSP restrita a `'self'`, `X-Frame-Options: DENY`, `nosniff`,
  `Referrer-Policy` e HSTS fora do ambiente de desenvolvimento.
- **Erros:** o handler global devolve ProblemDetails sem stack trace. Todo log leva o
  `X-Correlation-Id` e nunca registra senha.
- **Segredos fora do código:**
  - connection string em `appsettings.Production.json` no servidor, ou em variável de ambiente
    no Docker;
  - `.env` local para o Docker;
  - nada disso vai para o git (`.gitignore`) nem para o pacote (`publicar.ps1` confere).

## Dados

- O schema está em [`backend/database/001_schema.sql`](../database/001_schema.sql): 10 tabelas e a view
  `casas_nunca_faladas`.
- É o modelo do Supabase **sem** o RLS aberto, os grants públicos e o realtime, que eram do
  Supabase.
- Regras de valores ficam no próprio banco:
  - `status` ∈ livre/falado/cartas/bloqueado;
  - `tipo` ∈ admin/assistente;
  - login único sem diferenciar maiúsculas.
- **Fluxos atômicos (transação):**
  - encerrar ciclo: cria o ciclo, tira a foto das casas em `historico_casas` e zera as visitadas;
  - designar território: grava a designação e os trabalhos juntos;
  - reordenar ruas e casas: um único `UPDATE ... FROM unnest`;
  - criar o primeiro admin: com trava;
  - gerenciamento em lote.
- **Datas:**
  - "hoje" é sempre a data de **Brasília** (`IRelogio`), no servidor e nas telas;
  - o front não usa `toISOString()` para datas: ver `frontend/src/lib/datas.js`.

O importador fica em `backend/tools/Territorios.Importador`:

- lê o backup do Supabase direto do `.gz` (blocos `COPY`) e grava numa única transação;
- transforma as senhas em hash, passa os logins para minúsculas e normaliza os status;
- recusa gravar num banco que já tem dados.

## Front (`frontend/`)

- React 19 + Vite + JavaScript, Tailwind 4, React Router, `lucide-react` e `@dnd-kit`.
- As telas foram **portadas** do Next.js sem redesenho, e os endereços continuam os mesmos
  (`/territorio/:id`, `/quadra/:id`). Os links antigos do WhatsApp seguem funcionando.

| Pasta | O que tem |
|---|---|
| `src/services/` | `api.js` (fetch, erros em ProblemDetails, sessão perdida) e `recursos.js` (uma função por rota da API) |
| `src/contexts/` | sessão do usuário, lida de `GET /api/auth/eu` (substitui o antigo `localStorage`) |
| `src/pages/`, `src/features/admin/`, `src/components/` | telas, módulos do painel e componentes |
| `src/config/congregacao.js` | o que muda de uma congregação para outra |

- **Tempo real da quadra:** consulta a cada 5 segundos enquanto a aba está visível. Substitui o
  canal realtime do Supabase.
- **Em desenvolvimento,** o Vite (porta 5173) repassa `/api` para a API (`dotnet run`, porta 5080).

## Testes

| Projeto | O que cobre | Como roda |
|---|---|---|
| `Territorios.UnitTests` | regras do Core e services da Application (xUnit + NSubstitute + `FakeTimeProvider`) | `dotnet test` |
| `Territorios.IntegrationTests` | a API inteira contra um PostgreSQL 18 real (Testcontainers): matriz de permissões, login e rate limit, sessão derrubada ao rebaixar, ciclo atômico, designação 409, reordenação, nenhuma senha nas respostas | `dotnet test` (precisa do Docker ligado) |
| `Territorios.ArchitectureTests` | direção das dependências e convenções (NetArchTest) | `dotnet test` |

## Decisões e exceções

| Decisão | Motivo |
|---|---|
| **Sem a camada Client** | O sistema não chama nenhum serviço externo em tempo de execução. A leitura do backup do Supabase é uma ferramenta de uso único e fica em `backend/tools/`, fora da solução principal. |
| **Dapper em vez de Entity Framework** | São poucas tabelas e consultas diretas. O SQL fica explícito e parametrizado em cada repositório, e operações em lote (`unnest`, `insert ... select`) saem simples. |
| **Cookie HttpOnly em vez de JWT** | As telas e a API estão no mesmo endereço. O cookie não fica acessível ao JavaScript, então um XSS não consegue roubar a sessão, e não é preciso guardar token no navegador. |
| **Consulta a cada 5s em vez de WebSocket** | A hospedagem compartilhada (IIS) e o uso (poucos publicadores por quadra) não justificam SignalR. 5 segundos são suficientes para ver a marcação de outro publicador. |
| **Telas e API num único site** | Um só deploy, sem CORS e com o cookie `SameSite` funcionando naturalmente. O fallback do SPA (`index.html`) vale para tudo fora de `/api`; uma rota de API inexistente dá 404 `ROTA_NAO_ENCONTRADA`. |
| **Chaves do cookie em arquivo, sem criptografia em disco** | As chaves de Data Protection ficam em `App_Data/keys` (SmarterASP) ou num volume (Docker), para ninguém ser desconectado quando o servidor reinicia. Na hospedagem compartilhada não há certificado nem DPAPI confiável para cifrá-las. Por isso o ASP.NET registra um aviso na inicialização (`XmlKeyManager[35]`). O risco é aceito: a pasta não é servida ao navegador e só o usuário do site a lê. |
| **"Não faladas" do relatório inclui a casa bloqueada** | É o mesmo comportamento do site antigo: o relatório lista o status de cada casa, e a bloqueada aparece com o seu status. |
| **Governança Orram** | Projeto da congregação, sem dados nem infraestrutura da Orram. Segue o padrão de arquitetura da Orram a pedido do responsável, mas não passa pela submissão à TI. |

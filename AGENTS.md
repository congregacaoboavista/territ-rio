# Instruções para agentes — Territórios Boa Vista

Responda e escreva textos de interface, mensagens de erro e documentação em **português do Brasil**.

## Stack

- **API:** ASP.NET Core 10 (`backend/`), em camadas. Detalhes em `backend/docs/ARQUITETURA.md`.
- **Telas:** React 19 + Vite + **JavaScript** (sem TypeScript), Tailwind 4 e React Router 8 em
  modo biblioteca (`frontend/`).
- **Banco:** PostgreSQL 18, com o schema em `backend/database/001_schema.sql`, acessado com Dapper. Não há
  Entity Framework.
- O Next.js e o Supabase **foram removidos**. Não reintroduza `@supabase/*`, `next/*` nem
  `localStorage` para login.

## Regras das camadas

Os testes de arquitetura quebram se estas regras forem violadas:

- O **Core** não depende de nada.
- A **Application** depende só de Core e Shared.
- A **Infrastructure** implementa os contratos do Core.
- Os **controllers** são finos e `sealed`:
  - validam o request, chamam o service e devolvem `this.ParaResposta(resultado)`;
  - não usam repositórios nem a Infrastructure.
- **Regra de negócio** fica no service ou em `Core/Regras`, nunca no controller nem no SQL.
- **Erros esperados** voltam como `Resultado`/`Erro` com um código de `CodigosErro`, e não como
  exceção.
- **SQL** é sempre parametrizado (`@parametro`), nunca concatenado.
- **"Hoje"** vem de `IRelogio` (fuso de Brasília). No front, use `src/lib/datas.js`, nunca
  `toISOString()` para datas.

## Permissões

- A política padrão exige login. Uma rota aberta precisa de `[AllowAnonymous]` explícito.
- Os `[Authorize]` da classe e do método **se somam**. Por isso a classe leva a política mais
  fraca (`Logado`) e cada ação de admin declara `[Authorize(Policy = Politicas.Admin)]`.
- Toda rota nova entra na matriz de `backend/tests/Territorios.IntegrationTests/PermissoesTests.cs`.

## Segurança

- Nunca coloque connection string, senha ou chave em arquivo versionado.
  - Local: `.env` e `dotnet user-secrets`.
  - Servidor: `appsettings.Production.json`.
- Nenhuma resposta da API pode conter `senha` ou `senha_hash`.
- Não imprima dados de usuários (login, senha, hash) em log, teste ou terminal.

## Comandos

```powershell
cd backend;  dotnet build;  dotnet test           # a integração usa Testcontainers: Docker ligado
cd frontend; npm run lint;  npm run build
docker compose up -d --build                      # site em http://localhost:<APP_PORTA>
powershell -ExecutionPolicy Bypass -File backend\publicar.ps1   # pacote para a SmarterASP
```

Antes de dizer que uma mudança está pronta, rode `dotnet test` e, se mexeu nas telas,
`npm run lint` e `npm run build`.

## Convenções

- **JSON da API:** snake_case.
- **Mensagens de validação:** em pt-BR, nas constantes de `Shared/Requests/Mensagem.cs`.
- **Front:**
  - toda chamada HTTP passa por `src/services/recursos.js`, que usa `src/services/api.js`;
  - o alias `@` aponta para `src/`.
- **O que muda por congregação:** `frontend/src/config/congregacao.js`, o `<title>` do
  `frontend/index.html` e as imagens em `frontend/public/`.

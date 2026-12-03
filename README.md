# Controle de Territórios — Boa Vista

Sistema de mapas e territórios da congregação:

- os publicadores marcam as casas visitadas pelo celular, sem login;
- os responsáveis acompanham designações, ciclos e relatórios no painel.

| Parte | Tecnologia |
|---|---|
| Telas | React 19 + Vite + JavaScript + Tailwind 4 (`frontend/`) |
| API | ASP.NET Core 10 em camadas: Api, Application, Core, Infrastructure, Shared (`backend/`) |
| Banco | PostgreSQL 18 (`backend/database/001_schema.sql`) |
| Hospedagem | SmarterASP.NET (IIS): um único site entrega as telas e a API |

**Documentação**

- [backend/docs/ARQUITETURA.md](backend/docs/ARQUITETURA.md): camadas, segurança e decisões.
- [backend/docs/DEPLOY_SMARTERASP.md](backend/docs/DEPLOY_SMARTERASP.md): como publicar no servidor.
- [backend/docs/COMO_DUPLICAR.md](backend/docs/COMO_DUPLICAR.md): como montar para outra congregação.

---

## Rodar no computador com Docker

Este é o jeito mais simples. Sobe o banco e o site na imagem **`congregacao-boa-vista`**.

```powershell
# 1. Configuração local (o .env nunca vai para o git)
Copy-Item .env.example .env
#    abra o .env e troque POSTGRES_PASSWORD por uma senha longa

# 2. Banco + site
docker compose up -d --build

# 3. (uma vez) Trazer os dados do backup do Supabase
#    antes, preencha BACKUP_PASTA e BACKUP_ARQUIVO no .env
docker compose --profile importar run --rm importador
```

Abra **http://localhost:8080**. Se a porta 8080 estiver ocupada, troque `APP_PORTA` no `.env`.

| Comando | Para quê |
|---|---|
| `docker compose ps` | ver se o banco e o site estão saudáveis (`healthy`) |
| `docker compose logs -f app` | acompanhar o log do site |
| `docker compose down` | parar; os dados ficam no volume |
| `docker compose down -v` | parar e **apagar** o banco e as sessões |

O banco fica acessível só pela sua máquina, em `localhost:5433`, com usuário e banco
`territorios` e a senha do `.env`.

## Rodar para desenvolver

Você precisa de .NET SDK 10, Node.js 22.22+ e o banco do Docker rodando (`docker compose up -d db`).

```powershell
# API (porta 5080). A connection string fica nos "user secrets", fora do projeto:
cd backend\src\Territorios.Api
dotnet user-secrets set "ConnectionStrings:Territorios" "Host=localhost;Port=5433;Database=territorios;Username=territorios;Password=<senha do .env>"
dotnet run

# Telas (porta 5173, repassa /api para a 5080), em outro terminal:
cd frontend
npm install
npm run dev
```

Abra **http://localhost:5173**. Em desenvolvimento, a documentação da API fica em
http://localhost:5080/scalar.

## Testes e verificação

```powershell
cd backend
dotnet test          # unitários, arquitetura e integração (a integração precisa do Docker ligado)

cd ..\frontend
npm run lint
npm run build
```

## Publicar

```powershell
powershell -ExecutionPolicy Bypass -File backend\publicar.ps1
```

O script gera `backend\publicado\site`. O passo a passo está em [backend/docs/DEPLOY_SMARTERASP.md](backend/docs/DEPLOY_SMARTERASP.md).

---

## Estrutura

```
backend/                            ── BACK-END (.NET 10)
  Territorios.slnx
  src/
    Territorios.Api/                Controllers, autenticação, middleware, Program.cs
    Territorios.Application/        Services por funcionalidade
    Territorios.Core/               Entidades, enums, contratos e regras
    Territorios.Infrastructure/     Repositórios Dapper, UnitOfWork, hash de senha
    Territorios.Shared/             Requests, Responses, Resultado e erros
  tests/                            UnitTests, IntegrationTests, ArchitectureTests
  tools/Territorios.Importador/     importa o backup do Supabase (uso único)
  database/
    001_schema.sql                  estrutura do banco
    supabase-legado/                scripts antigos do Supabase (só histórico)
  docs/                             arquitetura, publicação e como duplicar
  publicar.ps1                      junta front + back no pacote do servidor

frontend/                           ── FRONT-END (React + Vite)
  public/                           logo e imagem do mapa
  src/pages, features, components   telas
  src/services/                     chamadas à API
  src/config/congregacao.js         o que muda de uma congregação para outra

Dockerfile, docker-compose.yml      imagem congregacao-boa-vista (front + back + banco)
```

## Segurança, em resumo

- As senhas ficam no banco só como hash (PBKDF2-SHA512 com salt). Nenhuma tela ou resposta da API
  mostra a senha ou o hash.
- O login é um cookie `HttpOnly`, que o JavaScript não lê. A API confere as permissões em toda
  operação.
- Os segredos (`.env`, `appsettings.Production.json`, chaves em `App_Data`, backups) nunca vão
  para o git.

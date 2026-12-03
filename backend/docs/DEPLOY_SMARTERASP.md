# Publicar na SmarterASP.NET

O site inteiro (as telas em React e a API .NET) roda como **um único site ASP.NET Core** no IIS
da SmarterASP. O banco é um **PostgreSQL** criado no mesmo painel.

```
Navegador ──https──► Site ASP.NET Core (IIS)  ──►  PostgreSQL (SmarterASP)
                     ├─ wwwroot/  telas React
                     └─ /api/...  API .NET
```

> **Antes de tudo:** os dados do Supabase já estão no backup
> `db_cluster-29-11-2026@00-43-05.backup.gz`. Não é preciso reativar o Supabase.

---

## O que você precisa no seu computador

- **.NET SDK 10**: `dotnet --version` deve mostrar `10.x`.
- **Node.js 22.22 ou mais novo**: `node --version`.
- **pgAdmin** ou o **psql**, para criar as tabelas.
- O arquivo de backup do Supabase.

---

## 1. Criar o banco PostgreSQL

1. No painel da SmarterASP, crie um banco **PostgreSQL**.
2. Anote os cinco dados de conexão:

   | Dado | Exemplo |
   |---|---|
   | servidor (host) | `pgsql-xxxx.site4now.net` |
   | porta | `5432` |
   | nome do banco | `db_xxxx_territorios` |
   | usuário | `db_xxxx_territorios_admin` |
   | senha | a que você definiu |

3. Se o painel pedir, libere a conexão remota para o IP do seu computador: os passos 2 e 3 rodam
   da sua máquina.

Esses cinco dados formam a **connection string**, usada nos passos 3 e 6:

```
Host=<servidor>;Port=5432;Database=<banco>;Username=<usuário>;Password=<senha>
```

> Se a conexão for recusada por exigir SSL, acrescente `;SSL Mode=Require` no fim.

## 2. Criar as tabelas

Rode o arquivo [`backend/database/001_schema.sql`](../database/001_schema.sql) **uma única vez**, no banco
vazio. Ele cria as 10 tabelas, os índices e a view.

- **Pelo pgAdmin:** conecte no banco, abra o **Query Tool**, carregue o arquivo e execute.
- **Pelo psql:**

  ```powershell
  psql "host=<servidor> port=5432 dbname=<banco> user=<usuário>" -f backend\database\001_schema.sql
  ```

  O psql pede a senha.

Não rode os arquivos de `backend/database/supabase-legado/`. Eles são só o histórico do Supabase.

## 3. Importar os dados do backup

O importador lê o backup do Supabase, transforma as senhas em hash (PBKDF2) e grava tudo numa
única transação. Ele **recusa** gravar num banco que já tem dados, então não há risco de duplicar.

No PowerShell, na pasta do projeto:

```powershell
# A connection string fica só nesta janela do terminal.
$env:IMPORTADOR_DESTINO = 'Host=<servidor>;Port=5432;Database=<banco>;Username=<usuário>;Password=<senha>'

# 1) Só confere o backup, sem gravar nada:
dotnet run --project backend\tools\Territorios.Importador -- --arquivo "C:\caminho\do\backup.backup.gz" --simular

# 2) Importa de verdade:
dotnet run --project backend\tools\Territorios.Importador -- --arquivo "C:\caminho\do\backup.backup.gz"

# 3) Apaga a senha da memória do terminal:
Remove-Item Env:IMPORTADOR_DESTINO
```

Se tudo deu certo, o resultado mostra:

| Tabela | Linhas |
|---|---|
| `territorios` | 1 |
| `quadras` | 4 |
| `enderecos` | 128 (111 livres, 13 falados, 3 cartas, 1 bloqueado) |
| `usuarios` | 3 |

O importador mostra só contagens. Nunca mostra login, senha ou hash.

## 4. Gerar o pacote do site

```powershell
powershell -ExecutionPolicy Bypass -File backend\publicar.ps1
```

O script faz quatro coisas:

1. compila as telas;
2. coloca as telas dentro da API;
3. publica a API em **`backend\publicado\site`**;
4. confere que nenhum segredo entrou no pacote: `appsettings.Production.json`, `.env`, backups e
   chaves.

> Se a SmarterASP não tiver o .NET 10, use
> `backend\publicar.ps1 -Autocontido`. O pacote fica maior porque leva o .NET junto.

Não rode o site a partir de `backend\publicado\site` antes de enviar. Se rodar, ele cria uma pasta
`App_Data` com chaves locais. Para limpar, basta rodar o script de novo.

## 5. Enviar para o servidor

O site precisa ficar na **raiz** do domínio, e não numa subpasta ou aplicação virtual.

- **Por FTP:** envie o **conteúdo** de `backend\publicado\site` (não a pasta em si) para a pasta raiz do
  site.
- **Por Web Deploy:** use o perfil de publicação do painel. **Não** marque a opção de remover os
  arquivos extras do destino. Se marcar, ela apaga o `appsettings.Production.json` e a
  `App_Data` do servidor.

No painel, confirme que o site está configurado para **ASP.NET Core / .NET 10**.

## 6. Criar a configuração de produção (só no servidor)

Pelo gerenciador de arquivos do painel, crie o arquivo **`appsettings.Production.json`** na raiz do
site, ao lado do `Territorios.Api.dll`:

```json
{
  "ConnectionStrings": {
    "Territorios": "Host=<servidor>;Port=5432;Database=<banco>;Username=<usuário>;Password=<senha>"
  }
}
```

- Esse arquivo **nunca** vai para o git. O `.gitignore` e o `publicar.ps1` impedem isso.
- Os envios seguintes não sobrescrevem esse arquivo, porque ele não existe no pacote.

## 7. Liberar a gravação na pasta `App_Data`

O site guarda em `App_Data\keys` as chaves que assinam o cookie de login. É por causa delas que
ninguém é desconectado quando o servidor reinicia.

1. Crie a pasta `App_Data` na raiz do site, se ela ainda não existir.
2. No painel, dê **permissão de gravação** nessa pasta para o usuário do site.

O IIS não serve arquivos de `App_Data` para o navegador.

## 8. Domínio e HTTPS

1. Aponte o domínio para o site no painel.
2. Ative o **SSL** do domínio.

**Sem HTTPS, o login não funciona.** O cookie de sessão é marcado como "só HTTPS", então o
navegador não o envia por `http://`.

Com o HTTPS funcionando, ative o redirecionamento automático de `http` para `https` acrescentando
ao `appsettings.Production.json`:

```json
  "Seguranca": { "RedirecionarHttps": true }
```

## 9. Conferir

| Teste | O que deve acontecer |
|---|---|
| `https://<seu-domínio>/health` | aparece **Healthy**; é o site conseguindo falar com o banco |
| `https://<seu-domínio>/` | o mapa com os territórios |
| abrir um link de quadra antigo, do WhatsApp | a quadra abre direto |
| `/login` com um dos 3 usuários migrados | entra no painel |
| marcar uma casa sem login | a casa muda de cor e a data é a de hoje |

---

## Publicar uma versão nova depois

1. Rode `backend\publicar.ps1` de novo.
2. Envie para o servidor um arquivo chamado **`app_offline.htm`** com qualquer texto, por exemplo
   "Atualizando, volte em 1 minuto". O IIS para o site e libera as DLLs.
3. Envie o conteúdo de `backend\publicado\site`.
4. Apague o `app_offline.htm`.

O `appsettings.Production.json` e a `App_Data` ficam no servidor e não são tocados.

---

## Problemas comuns

| Sintoma | Causa provável | O que fazer |
|---|---|---|
| **HTTP Error 500.30** (o site não inicia) | falta o `appsettings.Production.json`, ou a connection string está errada | confira o passo 6 |
| **HTTP Error 500.31 / 500.32** | o servidor não tem o .NET 10, ou o pool do IIS é de 32 bits | publique com `-Autocontido`; para pool de 32 bits, use `-Autocontido -Runtime win-x86` |
| `/health` mostra **Unhealthy** | o site não alcança o banco | confira host, usuário e senha; teste acrescentar `;SSL Mode=Require` |
| o login volta sempre para a tela de entrar | o site está sendo aberto por `http://` | use `https://` (passo 8) |
| todo mundo é desconectado a cada atualização | a `App_Data` foi apagada ou não aceita gravação | passos 5 e 7 |
| "Muitas tentativas" no login | proteção contra força bruta: 10 tentativas a cada 5 minutos por IP | espere 5 minutos |
| erro 500 sem detalhe | o erro fica no log do servidor | no `web.config`, troque `stdoutLogEnabled="false"` por `"true"`, crie a pasta `logs`, reproduza o erro, leia o arquivo e **desligue de novo** |

---

## Segurança: faça depois da migração

- [ ] **Troque a senha dos 3 usuários migrados** em *Painel → Gerenciar Usuários*. No Supabase, essas
      senhas ficavam em texto puro e qualquer visitante do site antigo conseguia lê-las.
- [ ] **Guarde o backup do Supabase em lugar seguro e apague-o da pasta Downloads.** Ele contém as
      senhas antigas em texto puro.
- [ ] Use uma senha forte e exclusiva para o banco da SmarterASP.
- [ ] Nunca envie o `appsettings.Production.json` para o git nem por mensagem.

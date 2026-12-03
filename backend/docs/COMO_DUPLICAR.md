# Como montar o sistema para uma congregação nova

Cada congregação tem o próprio site e o próprio banco. O sistema começa vazio: os territórios, as
quadras e os endereços são cadastrados depois, pelo painel.

Tempo estimado: 30 minutos.

---

## 1. Copiar o código

1. Crie um repositório **vazio** (sem README) na conta da congregação nova: GitHub, Azure DevOps
   ou outro.
2. Envie este projeto para lá, com o histórico inteiro.

## 2. Ajustar para a congregação

Tudo o que muda de uma congregação para outra fica em três lugares.

**a) `frontend/src/config/congregacao.js`**

| Campo | O que é |
|---|---|
| `nome` | Aparece no topo: "Territórios **nome**" |
| `bairroPadrao` | Usado quando o território não tem bairro cadastrado |
| `tituloAba` | Nome na aba do navegador |
| `mapaImagem` | Deixe como está. Se trocar a imagem, só aumente o `?v=` |
| `REGIOES_MAPA` | Deixe `{}`. As posições são calibradas pelo painel (passo 5) |

**b) `frontend/index.html`:** troque o texto de `<title>` pelo mesmo `tituloAba`.

**c) Imagens em `frontend/public/`:**
- `mapa-geral.jpg`: o mapa da congregação nova, com o mesmo nome de arquivo;
- `logo.png`: o ícone (opcional).

Faça o commit e envie.

## 3. Criar o banco

Siga os passos **1 e 2** do [DEPLOY_SMARTERASP.md](DEPLOY_SMARTERASP.md):

1. crie um banco PostgreSQL;
2. rode `backend/database/001_schema.sql` nele.

**Não** rode o importador. Ele serve só para trazer dados do Supabase antigo, e a congregação nova
começa vazia.

> Para testar no computador antes, use o Docker (veja o [README](../../README.md)). O
> `docker compose up -d --build` já cria o banco vazio com o schema.

## 4. Publicar

Siga os passos **4 a 9** do [DEPLOY_SMARTERASP.md](DEPLOY_SMARTERASP.md):

1. gere o pacote com `backend\publicar.ps1`;
2. envie para o servidor;
3. crie o `appsettings.Production.json` com a connection string do banco novo;
4. libere a gravação na `App_Data`;
5. ative o HTTPS.

## 5. Primeiro acesso

1. Abra o site e entre em `/login`.
2. Como o banco está vazio, aparece a tela **Primeiro acesso**. Crie o administrador principal com
   uma senha forte. Essa tela só funciona enquanto não existe nenhum usuário.
3. No painel:
   - **Cadastro:** crie os territórios (com nomes terminando no número, ex. `TERRITÓRIO 01`), as
     quadras e os endereços.
   - **Gerenciamento → Responsáveis:** cadastre os grupos e os dirigentes.
   - **Designações → Calibrar:** arraste cada território para o lugar certo no mapa e clique em
     **Salvar posições**.
   - **Gerenciar Usuários:** crie os assistentes. Eles veem o painel, mas não cadastram nem
     apagam.

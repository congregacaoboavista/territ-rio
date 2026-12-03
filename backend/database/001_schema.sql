-- ============================================================================
--  TERRITÓRIOS — estrutura do banco (PostgreSQL 13+; testado no 18)
--
--  Rode num banco VAZIO. É o mesmo modelo que existia no Supabase, sem as
--  partes que só faziam sentido lá (RLS aberto para "anon", grants públicos,
--  publicação de realtime). Quem acessa o banco agora é só a API .NET.
--
--  Mudanças em relação ao Supabase:
--    * usuarios.senha (texto puro)  ->  usuarios.senha_hash (PBKDF2 com salt)
--    * login único sem diferenciar maiúsculas/minúsculas
--    * tipo de usuário e status da casa limitados aos valores válidos
-- ============================================================================

-- ----------------------------------------------------------------------------
-- Usuários do painel
-- ----------------------------------------------------------------------------
create table usuarios (
  id          uuid        not null default gen_random_uuid(),
  nome        text        not null,
  login       text        not null,
  senha_hash  text        not null,
  tipo        text        not null default 'assistente',
  created_at  timestamptz not null default now(),
  constraint usuarios_pkey primary key (id),
  constraint usuarios_tipo_check check (tipo in ('admin', 'assistente')),
  constraint usuarios_login_minusculo check (login = lower(login))
);

create unique index usuarios_login_unico on usuarios (lower(login));


-- ----------------------------------------------------------------------------
-- Territórios, quadras e casas
-- ----------------------------------------------------------------------------
create table territorios (
  id      uuid not null default gen_random_uuid(),
  nome    text not null,
  bairro  text,
  constraint territorios_pkey primary key (id)
);

create table quadras (
  id             uuid not null default gen_random_uuid(),
  territorio_id  uuid,
  nome           text not null,
  constraint quadras_pkey primary key (id),
  constraint quadras_territorio_id_fkey foreign key (territorio_id)
    references territorios (id) on delete cascade
);

create index quadras_territorio_idx on quadras (territorio_id);

-- status: livre | falado | cartas | bloqueado
-- is_bloqueado: casa marcada como "Não Visitar" pela administração
create table enderecos (
  id            uuid    not null default gen_random_uuid(),
  quadra_id     uuid,
  rua           text    not null,
  numero        text    not null,
  status        text    not null default 'livre',
  data_visita   date,
  is_bloqueado  boolean not null default false,
  ordem_rua     bigint  not null default 0,
  ordem         integer not null default 0,
  constraint enderecos_pkey primary key (id),
  constraint enderecos_quadra_id_fkey foreign key (quadra_id)
    references quadras (id) on delete cascade,
  constraint enderecos_status_check check (status in ('livre', 'falado', 'cartas', 'bloqueado'))
);

create index enderecos_quadra_idx on enderecos (quadra_id);


-- ----------------------------------------------------------------------------
-- Responsáveis, designações e mapa
-- ----------------------------------------------------------------------------
create table responsaveis (
  id          uuid        not null default gen_random_uuid(),
  nome        text        not null,
  tipo        text        not null default 'grupo',
  cor         text        not null default '#0A4D3C',
  ordem       integer     not null default 0,
  ativo       boolean     not null default true,
  created_at  timestamptz not null default now(),
  dia_semana  smallint,
  constraint responsaveis_pkey primary key (id),
  constraint responsaveis_tipo_check check (tipo in ('grupo', 'dia')),
  constraint responsaveis_dia_semana_check check (dia_semana is null or (dia_semana between 0 and 6))
);

create table designacoes (
  id                uuid        not null default gen_random_uuid(),
  territorio_id     uuid        not null,
  responsavel_id    uuid,
  territorio_nome   text        not null,
  responsavel_nome  text        not null,
  responsavel_cor   text,
  data_designacao   date        not null default current_date,
  data_devolucao    date,
  observacao        text,
  created_at        timestamptz not null default now(),
  constraint designacoes_pkey primary key (id),
  constraint designacoes_territorio_id_fkey foreign key (territorio_id)
    references territorios (id) on delete cascade,
  constraint designacoes_responsavel_id_fkey foreign key (responsavel_id)
    references responsaveis (id) on delete set null
);

create index designacoes_territorio_idx on designacoes (territorio_id);
create index designacoes_abertas_idx on designacoes (data_devolucao) where data_devolucao is null;
-- Um território só pode estar designado para um responsável por vez.
create unique index designacoes_uma_aberta_por_territorio on designacoes (territorio_id) where data_devolucao is null;

-- Posição de cada território sobre a imagem do mapa, em porcentagem.
create table territorio_mapa (
  territorio_id  uuid        not null,
  x              numeric     not null,
  y              numeric     not null,
  w              numeric     not null,
  h              numeric     not null,
  atualizado_em  timestamptz not null default now(),
  constraint territorio_mapa_pkey primary key (territorio_id),
  constraint territorio_mapa_territorio_id_fkey foreign key (territorio_id)
    references territorios (id) on delete cascade
);


-- ----------------------------------------------------------------------------
-- Ciclos (foto da situação de cada casa antes de zerar)
-- ----------------------------------------------------------------------------
create table ciclos (
  id                 uuid        not null default gen_random_uuid(),
  nome               text,
  data_inicio        date,
  data_reset         timestamptz not null default now(),
  total_casas        integer     not null default 0,
  total_falados      integer     not null default 0,
  total_cartas       integer     not null default 0,
  total_nao_falados  integer     not null default 0,
  total_bloqueados   integer     not null default 0,
  observacao         text,
  constraint ciclos_pkey primary key (id)
);

create table historico_casas (
  id               uuid    not null default gen_random_uuid(),
  ciclo_id         uuid    not null,
  endereco_id      uuid,
  territorio_nome  text,
  quadra_nome      text,
  rua              text,
  numero           text,
  status           text,
  falado           boolean not null default false,
  data_visita      date,
  constraint historico_casas_pkey primary key (id),
  constraint historico_casas_ciclo_id_fkey foreign key (ciclo_id)
    references ciclos (id) on delete cascade
);

create index historico_casas_ciclo_idx on historico_casas (ciclo_id);
create index historico_casas_endereco_idx on historico_casas (endereco_id);


-- ----------------------------------------------------------------------------
-- Trabalhos (grade do Gerenciamento: quem trabalhou cada quadra em cada dia)
-- ----------------------------------------------------------------------------
create table trabalhos (
  id                uuid        not null default gen_random_uuid(),
  territorio_id     uuid        not null,
  quadra_id         uuid        not null,
  responsavel_id    uuid,
  designacao_id     uuid,
  territorio_nome   text        not null,
  quadra_nome       text        not null,
  responsavel_nome  text        not null,
  responsavel_cor   text,
  data              date        not null default current_date,
  observacao        text,
  created_at        timestamptz not null default now(),
  constraint trabalhos_pkey primary key (id),
  constraint trabalhos_territorio_id_fkey foreign key (territorio_id)
    references territorios (id) on delete cascade,
  constraint trabalhos_quadra_id_fkey foreign key (quadra_id)
    references quadras (id) on delete cascade,
  constraint trabalhos_responsavel_id_fkey foreign key (responsavel_id)
    references responsaveis (id) on delete set null,
  constraint trabalhos_designacao_id_fkey foreign key (designacao_id)
    references designacoes (id) on delete cascade
);

create index trabalhos_quadra_idx on trabalhos (quadra_id, data);
create index trabalhos_territorio_idx on trabalhos (territorio_id, data);
create index trabalhos_data_idx on trabalhos (data);
-- A mesma quadra não é lançada duas vezes para o mesmo responsável no mesmo dia.
create unique index trabalhos_sem_repetir on trabalhos (quadra_id, responsavel_id, data);


-- ----------------------------------------------------------------------------
-- Relatório: casas que passam ciclos sem ser faladas
-- ----------------------------------------------------------------------------
create view casas_nunca_faladas as
select endereco_id,
       max(territorio_nome) as territorio_nome,
       max(quadra_nome)     as quadra_nome,
       max(rua)             as rua,
       max(numero)          as numero,
       count(*)                                   as ciclos_registrados,
       count(*) filter (where falado)             as ciclos_falados,
       count(*) filter (where not falado)         as ciclos_sem_falar,
       round(100.0 * count(*) filter (where not falado) / nullif(count(*), 0), 0) as pct_sem_falar,
       max(data_visita)                           as ultima_vez_falado
  from historico_casas
 where endereco_id is not null
 group by endereco_id;

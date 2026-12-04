-- ============================================================================
--  MAPAS CONG — Fechamento de segurança (RLS real + login pelo Supabase Auth)
--
--  O QUE ESTE ARQUIVO FAZ
--  ----------------------
--  Hoje o site acessa o banco só com a chave anônima e as regras estão
--  abertas: qualquer visitante lê senhas, apaga territórios e se cadastra como
--  admin. Este arquivo fecha isso:
--
--    • Publicadores (SEM login) continuam LENDO o mapa e MARCANDO casas livres,
--      mas só através da função marcar_casa() — nada de escrever direto.
--    • Cadastro, exclusão, designações, ciclos e usuários passam a exigir um
--      usuário logado pelo Supabase Auth, com papel 'admin'.
--    • A antiga tabela "usuarios" (senha em texto puro) deixa de ser usada.
--
--  QUANDO RODAR
--  ------------
--  Rode no SQL Editor do Supabase JUNTO com o deploy da nova versão do código
--  (o site novo usa supabase.auth e a função marcar_casa). Enquanto o código
--  antigo estiver no ar, rodar isto QUEBRA a marcação e o login — por isso é
--  um "corte": banco + código ao mesmo tempo. Combine uma janela curta.
--
--  É seguro rodar de novo (tudo usa "if exists / if not exists / or replace").
--
--  PASSOS MANUAIS NO PAINEL DO SUPABASE (fora deste arquivo)
--  ---------------------------------------------------------
--   1. Authentication → Providers → Email: DESLIGUE "Confirm email"
--      (as contas são internas; não há caixa de e-mail para confirmar).
--   2. Authentication → Users → "Add user": crie o PRIMEIRO admin.
--        E-mail:  use o padrão <login>@territorios.local  (ex: rafael@territorios.local)
--        Senha:   uma senha NOVA e forte
--        Marque "Auto Confirm User".
--      Em "User Metadata" (opcional) coloque: { "nome": "Seu Nome" }
--   3. Rode a última linha deste arquivo para tornar esse usuário admin
--      (troque o e-mail).
--   4. Depois do corte, avise todos para trocar a senha: as antigas devem ser
--      tratadas como JÁ VAZADAS.
-- ============================================================================


-- ----------------------------------------------------------------------------
-- 1. PERFIS — papel de cada conta (ligado ao Supabase Auth)
--    O Auth guarda e-mail/senha com segurança; aqui guardamos só o papel.
-- ----------------------------------------------------------------------------
create table if not exists public.perfis (
  id         uuid primary key references auth.users(id) on delete cascade,
  nome       text,
  tipo       text not null default 'assistente' check (tipo in ('admin', 'assistente')),
  criado_em  timestamptz not null default now()
);

alter table public.perfis enable row level security;


-- Cria o perfil automaticamente quando um usuário é criado no Auth.
-- Começa como 'assistente'; você promove a 'admin' quando quiser (passo 3).
create or replace function public.handle_new_user()
returns trigger
language plpgsql
security definer
set search_path = public
as $$
begin
  insert into public.perfis (id, nome, tipo)
  values (
    new.id,
    coalesce(new.raw_user_meta_data->>'nome', split_part(new.email, '@', 1)),
    'assistente'
  )
  on conflict (id) do nothing;
  return new;
end;
$$;

drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created
  after insert on auth.users
  for each row execute function public.handle_new_user();


-- ----------------------------------------------------------------------------
-- 2. FUNÇÕES AUXILIARES — "quem está logado?" e "é admin?"
--    SECURITY DEFINER para poderem ler "perfis" sem cair na própria RLS
--    (evita recursão nas políticas).
-- ----------------------------------------------------------------------------
create or replace function public.e_admin()
returns boolean
language sql
stable
security definer
set search_path = public
as $$
  select exists (
    select 1 from public.perfis where id = auth.uid() and tipo = 'admin'
  );
$$;

create or replace function public.esta_logado()
returns boolean
language sql
stable
security definer
set search_path = public
as $$
  select exists (select 1 from public.perfis where id = auth.uid());
$$;


-- ----------------------------------------------------------------------------
-- 3. marcar_casa() — a ÚNICA escrita que o publicador anônimo pode fazer
--    Regras (iguais às da tela): só marca casa LIVRE e NÃO bloqueada, e só
--    para um dos status válidos. Roda como dono (SECURITY DEFINER), então
--    ignora a RLS — mas só toca a casa indicada e sob estas condições.
-- ----------------------------------------------------------------------------
create or replace function public.marcar_casa(p_endereco_id uuid, p_status text)
returns void
language plpgsql
security definer
set search_path = public
as $$
declare
  v_status text;
  v_bloq   boolean;
begin
  if p_status not in ('Falado', 'Cartas', 'bloqueado') then
    raise exception 'Status invalido';
  end if;

  select status, coalesce(is_bloqueado, false)
    into v_status, v_bloq
  from public.enderecos
  where id = p_endereco_id
  for update;

  if not found then
    raise exception 'Endereco nao encontrado';
  end if;

  -- Só deixa marcar o que está livre (sem status útil) e não bloqueado.
  -- Desmarcar, desbloquear e editar continuam sendo só do admin (escrita direta).
  if v_bloq or lower(coalesce(v_status, 'false')) not in ('false', 'null', '') then
    raise exception 'Casa nao esta livre';
  end if;

  update public.enderecos
     set status = p_status,
         data_visita = current_date
   where id = p_endereco_id;
end;
$$;

revoke all on function public.marcar_casa(uuid, text) from public;
grant execute on function public.marcar_casa(uuid, text) to anon, authenticated;


-- ----------------------------------------------------------------------------
-- 4. RLS — reescreve TODAS as políticas
--
--    Leitura pública (anon + logado): territorios, quadras, enderecos.
--    Leitura só logado: responsaveis, designacoes, trabalhos, ciclos,
--                       historico_casas, territorio_mapa, perfis.
--    Escrita: só admin, em tudo (o publicador escreve apenas via marcar_casa).
-- ----------------------------------------------------------------------------

-- Remove as políticas abertas antigas, onde existirem.
do $$
declare t text;
begin
  foreach t in array array[
    'responsaveis','designacoes','territorio_mapa','ciclos',
    'historico_casas','trabalhos'
  ] loop
    execute format('drop policy if exists "acesso_total_anon" on public.%I', t);
  end loop;
end $$;

-- Garante RLS ligada em todas (as 4 base estavam SEM RLS no 000).
alter table public.territorios     enable row level security;
alter table public.quadras         enable row level security;
alter table public.enderecos       enable row level security;
alter table public.responsaveis    enable row level security;
alter table public.designacoes     enable row level security;
alter table public.territorio_mapa enable row level security;
alter table public.ciclos          enable row level security;
alter table public.historico_casas enable row level security;
alter table public.trabalhos       enable row level security;
alter table public.usuarios        enable row level security;


-- 4a. Tabelas de LEITURA PÚBLICA -------------------------------------------
do $$
declare t text;
begin
  foreach t in array array['territorios','quadras','enderecos'] loop
    execute format('drop policy if exists "ler_publico"  on public.%I', t);
    execute format('drop policy if exists "admin_escreve" on public.%I', t);
    -- qualquer um lê
    execute format(
      'create policy "ler_publico" on public.%I for select to anon, authenticated using (true)', t);
    -- só admin escreve (insert/update/delete)
    execute format(
      'create policy "admin_escreve" on public.%I for all to authenticated using (public.e_admin()) with check (public.e_admin())', t);
  end loop;
end $$;


-- 4b. Tabelas de LEITURA SÓ LOGADO -----------------------------------------
do $$
declare t text;
begin
  foreach t in array array[
    'responsaveis','designacoes','trabalhos','ciclos',
    'historico_casas','territorio_mapa'
  ] loop
    execute format('drop policy if exists "ler_logado"   on public.%I', t);
    execute format('drop policy if exists "admin_escreve" on public.%I', t);
    -- qualquer usuário logado lê (admin usa o painel; assistente visualiza)
    execute format(
      'create policy "ler_logado" on public.%I for select to authenticated using (public.esta_logado())', t);
    -- só admin escreve
    execute format(
      'create policy "admin_escreve" on public.%I for all to authenticated using (public.e_admin()) with check (public.e_admin())', t);
  end loop;
end $$;


-- 4c. PERFIS ----------------------------------------------------------------
drop policy if exists "ler_proprio_ou_admin" on public.perfis;
drop policy if exists "admin_gerencia_perfis" on public.perfis;
-- cada um lê o próprio papel; admin lê todos
create policy "ler_proprio_ou_admin" on public.perfis
  for select to authenticated using (id = auth.uid() or public.e_admin());
-- só admin muda papéis
create policy "admin_gerencia_perfis" on public.perfis
  for all to authenticated using (public.e_admin()) with check (public.e_admin());


-- 4d. USUARIOS (tabela antiga) — ninguém mais acessa pela API --------------
drop policy if exists "acesso_total_anon" on public.usuarios;
-- (sem nenhuma política = RLS bloqueia tudo para anon/authenticated)


-- ----------------------------------------------------------------------------
-- 5. GRANTS no nível de tabela — defesa em profundidade
--    A RLS já barra, mas tiramos também a permissão bruta do anon de escrever.
-- ----------------------------------------------------------------------------
-- Zera tudo do anon e devolve só leitura onde o mapa precisa.
revoke all on all tables in schema public from anon;
grant select on public.territorios, public.quadras, public.enderecos to anon;

-- A view do relatório é só do admin logado.
revoke all on public.casas_nunca_faladas from anon;
grant select on public.casas_nunca_faladas to authenticated;

-- A tabela antiga de usuários não é mais exposta a ninguém pela API.
revoke all on public.usuarios from anon, authenticated;


-- ----------------------------------------------------------------------------
-- 6. VALIDAÇÃO DE COR — a cor do responsável vai direto para o style do site.
--    Exige formato #RRGGBB para não aceitar texto arbitrário.
-- ----------------------------------------------------------------------------
do $$
begin
  if not exists (
    select 1 from pg_constraint where conname = 'responsaveis_cor_hex'
  ) then
    alter table public.responsaveis
      add constraint responsaveis_cor_hex
      check (cor ~ '^#[0-9A-Fa-f]{6}$');
  end if;
end $$;


-- ============================================================================
--  7. PASSO 3 (manual) — TORNE O PRIMEIRO USUÁRIO ADMIN
--     Rode DEPOIS de criar o usuário no painel (Authentication → Users).
--     Troque o e-mail pelo que você cadastrou.
-- ============================================================================
-- update public.perfis set tipo = 'admin'
--   where id = (select id from auth.users where email = 'rafael@territorios.local');


-- ============================================================================
--  8. (OPCIONAL) Depois de confirmar que o login novo funciona, você pode
--     apagar de vez a tabela de senhas antigas:
-- ============================================================================
-- drop table if exists public.usuarios;

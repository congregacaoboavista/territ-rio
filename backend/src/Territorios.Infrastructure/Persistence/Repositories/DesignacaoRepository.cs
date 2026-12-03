using Npgsql;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Extensions;

namespace Territorios.Infrastructure.Persistence.Repositories;

internal sealed class DesignacaoRepository(ConexaoBanco banco) : RepositorioBase(banco), IDesignacaoRepository
{
    private const string Colunas = """
        id, territorio_id, responsavel_id, territorio_nome, responsavel_nome, responsavel_cor,
        data_designacao, data_devolucao, observacao, created_at
        """;

    private const string IndiceUmaAberta = "designacoes_uma_aberta_por_territorio";

    public Task<IReadOnlyList<Designacao>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<Designacao>(
            $"select {Colunas} from designacoes order by data_designacao desc, created_at desc", null, ct);

    public Task<bool> ExisteAbertaParaTerritorioAsync(Guid territorioId, CancellationToken ct) =>
        EscalarAsync<bool>(
            "select exists(select 1 from designacoes where territorio_id = @territorioId and data_devolucao is null)",
            new { territorioId }, ct);

    public async Task<bool> TentarInserirAsync(Designacao designacao, CancellationToken ct)
    {
        try
        {
            designacao.CreatedAt = await EscalarAsync<DateTime>(
                """
                insert into designacoes (id, territorio_id, responsavel_id, territorio_nome, responsavel_nome,
                                         responsavel_cor, data_designacao, observacao)
                values (@Id, @TerritorioId, @ResponsavelId, @TerritorioNome, @ResponsavelNome,
                        @ResponsavelCor, @DataDesignacao, @Observacao)
                returning created_at
                """,
                designacao, ct);
            return true;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation && ex.ConstraintName == IndiceUmaAberta)
        {
            return false;
        }
    }

    public async Task<bool> DevolverAsync(Guid id, DateOnly dataDevolucao, CancellationToken ct) =>
        await ExecutarAsync(
            "update designacoes set data_devolucao = @dataDevolucao where id = @id and data_devolucao is null",
            new { id, dataDevolucao }, ct) > 0;

    public Task<int> DevolverTodasAsync(DateOnly dataDevolucao, CancellationToken ct) =>
        ExecutarAsync(
            "update designacoes set data_devolucao = @dataDevolucao where data_devolucao is null",
            new { dataDevolucao }, ct);

    public Task<int> ExcluirAbertasAsync(CancellationToken ct) =>
        ExecutarAsync("delete from designacoes where data_devolucao is null", null, ct);

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync("delete from designacoes where id = @id", new { id }, ct) > 0;
}

internal sealed class TrabalhoRepository(ConexaoBanco banco) : RepositorioBase(banco), ITrabalhoRepository
{
    public Task<IReadOnlyList<Trabalho>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<Trabalho>(
            """
            select id, territorio_id, quadra_id, responsavel_id, designacao_id, territorio_nome, quadra_nome,
                   responsavel_nome, responsavel_cor, data, observacao, created_at
              from trabalhos
             order by data, created_at
            """,
            null, ct);

    public Task<int> InserirIgnorandoRepetidosAsync(IReadOnlyCollection<Trabalho> trabalhos, CancellationToken ct) =>
        trabalhos.Count == 0
            ? Task.FromResult(0)
            : ExecutarAsync(
                """
                insert into trabalhos (id, territorio_id, quadra_id, responsavel_id, designacao_id, territorio_nome,
                                       quadra_nome, responsavel_nome, responsavel_cor, data, observacao)
                values (@Id, @TerritorioId, @QuadraId, @ResponsavelId, @DesignacaoId, @TerritorioNome,
                        @QuadraNome, @ResponsavelNome, @ResponsavelCor, @Data, @Observacao)
                on conflict (quadra_id, responsavel_id, data) do nothing
                """,
                trabalhos, ct);

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync("delete from trabalhos where id = @id", new { id }, ct) > 0;
}

internal sealed class ResponsavelRepository(ConexaoBanco banco) : RepositorioBase(banco), IResponsavelRepository
{
    private const string Colunas = "id, nome, tipo, cor, ordem, ativo, created_at, dia_semana";

    public Task<IReadOnlyList<Responsavel>> ListarAsync(bool somenteAtivos, CancellationToken ct) =>
        ConsultarAsync<Responsavel>(
            $"select {Colunas} from responsaveis where (not @somenteAtivos or ativo) order by ordem, nome",
            new { somenteAtivos }, ct);

    public Task<Responsavel?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        ObterUmAsync<Responsavel>($"select {Colunas} from responsaveis where id = @id", new { id }, ct);

    public async Task InserirAsync(Responsavel responsavel, CancellationToken ct)
    {
        var gravado = await ObterUmAsync<Responsavel>(
            $"""
            insert into responsaveis (id, nome, tipo, cor, ativo, dia_semana, ordem)
            values (@Id, @Nome, @Tipo, @Cor, @Ativo, @DiaSemana,
                    (select coalesce(max(ordem), 0) + 1 from responsaveis))
            returning {Colunas}
            """,
            Parametros(responsavel), ct);

        responsavel.Ordem = gravado!.Ordem;
        responsavel.CreatedAt = gravado.CreatedAt;
    }

    public async Task<bool> AtualizarAsync(Responsavel responsavel, CancellationToken ct) =>
        await ExecutarAsync(
            """
            update responsaveis
               set nome = @Nome, tipo = @Tipo, cor = @Cor, ativo = @Ativo, dia_semana = @DiaSemana
             where id = @Id
            """,
            Parametros(responsavel), ct) > 0;

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync("delete from responsaveis where id = @id", new { id }, ct) > 0;

    private static object Parametros(Responsavel r) =>
        new { r.Id, r.Nome, Tipo = r.Tipo.ParaCodigo(), r.Cor, r.Ativo, r.DiaSemana };
}

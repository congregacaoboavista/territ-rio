using Npgsql;
using NpgsqlTypes;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.ValueObjects;

namespace Territorios.Infrastructure.Persistence.Repositories;

internal sealed class CicloRepository(ConexaoBanco banco) : RepositorioBase(banco), ICicloRepository
{
    private const string Colunas = """
        id, nome, data_inicio, data_reset, total_casas, total_falados, total_cartas,
        total_nao_falados, total_bloqueados, observacao
        """;

    public Task<IReadOnlyList<Ciclo>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<Ciclo>($"select {Colunas} from ciclos order by data_reset desc", null, ct);

    public Task<DateTime?> ObterDataUltimoResetAsync(CancellationToken ct) =>
        EscalarAsync<DateTime?>("select max(data_reset) from ciclos", null, ct);

    public Task InserirAsync(Ciclo ciclo, CancellationToken ct) =>
        ExecutarAsync(
            """
            insert into ciclos (id, nome, data_inicio, data_reset, total_casas, total_falados, total_cartas,
                                total_nao_falados, total_bloqueados, observacao)
            values (@Id, @Nome, @DataInicio, @DataReset, @TotalCasas, @TotalFalados, @TotalCartas,
                    @TotalNaoFalados, @TotalBloqueados, @Observacao)
            """,
            ciclo, ct);

    /// <summary>Grava a foto do ciclo com COPY binário: milhares de casas numa única ida ao banco.</summary>
    public async Task InserirHistoricoAsync(IReadOnlyCollection<HistoricoCasa> casas, CancellationToken ct)
    {
        if (casas.Count == 0)
            return;

        var conexao = await ConexaoAsync(ct);
        await using var importador = await conexao.BeginBinaryImportAsync(
            """
            copy historico_casas (id, ciclo_id, endereco_id, territorio_nome, quadra_nome, rua, numero,
                                  status, falado, data_visita)
            from stdin (format binary)
            """,
            ct);

        foreach (var casa in casas)
        {
            await importador.StartRowAsync(ct);
            await importador.WriteAsync(casa.Id, NpgsqlDbType.Uuid, ct);
            await importador.WriteAsync(casa.CicloId, NpgsqlDbType.Uuid, ct);
            await EscreverAsync(importador, casa.EnderecoId, NpgsqlDbType.Uuid, ct);
            await EscreverAsync(importador, casa.TerritorioNome, NpgsqlDbType.Text, ct);
            await EscreverAsync(importador, casa.QuadraNome, NpgsqlDbType.Text, ct);
            await EscreverAsync(importador, casa.Rua, NpgsqlDbType.Text, ct);
            await EscreverAsync(importador, casa.Numero, NpgsqlDbType.Text, ct);
            await EscreverAsync(importador, casa.Status, NpgsqlDbType.Text, ct);
            await importador.WriteAsync(casa.Falado, NpgsqlDbType.Boolean, ct);
            await EscreverAsync(importador, casa.DataVisita, NpgsqlDbType.Date, ct);
        }

        await importador.CompleteAsync(ct);
    }

    public Task<bool> ExisteAsync(Guid id, CancellationToken ct) =>
        EscalarAsync<bool>("select exists(select 1 from ciclos where id = @id)", new { id }, ct);

    public Task<IReadOnlyList<EstatisticaCasa>> ListarEstatisticasCasasAsync(int limite, CancellationToken ct) =>
        ConsultarAsync<EstatisticaCasa>(
            """
            select endereco_id, territorio_nome, quadra_nome, rua, numero, ciclos_registrados, ciclos_falados,
                   ciclos_sem_falar, pct_sem_falar, ultima_vez_falado
              from casas_nunca_faladas
             order by ciclos_sem_falar desc, territorio_nome, quadra_nome
             limit @limite
            """,
            new { limite }, ct);

    public Task<IReadOnlyList<HistoricoCasa>> ListarNaoFaladasAsync(Guid cicloId, CancellationToken ct) =>
        ConsultarAsync<HistoricoCasa>(
            """
            select id, ciclo_id, endereco_id, territorio_nome, quadra_nome, rua, numero, status, falado, data_visita
              from historico_casas
             where ciclo_id = @cicloId and not falado
             order by territorio_nome, quadra_nome, rua, numero
            """,
            new { cicloId }, ct);

    private static Task EscreverAsync<T>(NpgsqlBinaryImporter importador, T? valor, NpgsqlDbType tipo, CancellationToken ct) where T : class =>
        valor is null ? importador.WriteNullAsync(ct) : importador.WriteAsync(valor, tipo, ct);

    private static Task EscreverAsync<T>(NpgsqlBinaryImporter importador, T? valor, NpgsqlDbType tipo, CancellationToken ct) where T : struct =>
        valor is null ? importador.WriteNullAsync(ct) : importador.WriteAsync(valor.Value, tipo, ct);
}

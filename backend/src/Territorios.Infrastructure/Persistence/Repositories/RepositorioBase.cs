using Dapper;
using Npgsql;

namespace Territorios.Infrastructure.Persistence.Repositories;

/// <summary>Atalhos do Dapper que sempre usam a conexão e a transação da requisição.</summary>
internal abstract class RepositorioBase(ConexaoBanco banco)
{
    protected ConexaoBanco Banco => banco;

    protected async Task<IReadOnlyList<T>> ConsultarAsync<T>(string sql, object? parametros, CancellationToken ct)
    {
        var conexao = await banco.ObterAsync(ct);
        return (await conexao.QueryAsync<T>(Comando(sql, parametros, ct))).AsList();
    }

    protected async Task<T?> ObterUmAsync<T>(string sql, object? parametros, CancellationToken ct)
    {
        var conexao = await banco.ObterAsync(ct);
        return await conexao.QueryFirstOrDefaultAsync<T>(Comando(sql, parametros, ct));
    }

    protected async Task<T> EscalarAsync<T>(string sql, object? parametros, CancellationToken ct)
    {
        var conexao = await banco.ObterAsync(ct);
        return (await conexao.ExecuteScalarAsync<T>(Comando(sql, parametros, ct)))!;
    }

    protected async Task<int> ExecutarAsync(string sql, object? parametros, CancellationToken ct)
    {
        var conexao = await banco.ObterAsync(ct);
        return await conexao.ExecuteAsync(Comando(sql, parametros, ct));
    }

    protected async Task<NpgsqlConnection> ConexaoAsync(CancellationToken ct) => await banco.ObterAsync(ct);

    protected CommandDefinition Comando(string sql, object? parametros, CancellationToken ct) =>
        new(sql, parametros, banco.Transacao, cancellationToken: ct);

    protected void ExigirTransacao()
    {
        if (banco.Transacao is null)
            throw new InvalidOperationException("Esta operação precisa ser executada dentro de uma transação.");
    }
}

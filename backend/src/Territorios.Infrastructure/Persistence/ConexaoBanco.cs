using Npgsql;
using Territorios.Core.Contracts;

namespace Territorios.Infrastructure.Persistence;

/// <summary>
/// Conexão única por requisição (escopo). Abre na primeira consulta e guarda a
/// transação em andamento, para todos os repositórios participarem dela.
/// </summary>
internal sealed class ConexaoBanco(NpgsqlDataSource dataSource) : IAsyncDisposable
{
    private NpgsqlConnection? _conexao;

    public NpgsqlTransaction? Transacao { get; private set; }

    public async Task<NpgsqlConnection> ObterAsync(CancellationToken ct) =>
        _conexao ??= await dataSource.OpenConnectionAsync(ct);

    public async Task<NpgsqlTransaction> IniciarTransacaoAsync(CancellationToken ct)
    {
        if (Transacao is not null)
            throw new InvalidOperationException("Já existe uma transação em andamento nesta requisição.");

        var conexao = await ObterAsync(ct);
        Transacao = await conexao.BeginTransactionAsync(ct);
        return Transacao;
    }

    public void EncerrarTransacao() => Transacao = null;

    public async ValueTask DisposeAsync()
    {
        if (Transacao is not null)
            await Transacao.DisposeAsync();
        if (_conexao is not null)
            await _conexao.DisposeAsync();
    }
}

internal sealed class UnitOfWork(ConexaoBanco banco) : IUnitOfWork
{
    public async Task<ITransacao> IniciarTransacaoAsync(CancellationToken ct) =>
        new Transacao(banco, await banco.IniciarTransacaoAsync(ct));

    private sealed class Transacao(ConexaoBanco banco, NpgsqlTransaction transacao) : ITransacao
    {
        public Task ConfirmarAsync(CancellationToken ct) => transacao.CommitAsync(ct);

        // Descartar sem confirmar desfaz tudo (o Npgsql faz rollback no Dispose).
        public async ValueTask DisposeAsync()
        {
            try
            {
                await transacao.DisposeAsync();
            }
            finally
            {
                banco.EncerrarTransacao();
            }
        }
    }
}

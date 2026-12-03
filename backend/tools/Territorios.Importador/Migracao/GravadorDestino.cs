using Npgsql;
using Territorios.Importador.Backup;

namespace Territorios.Importador.Migracao;

/// <summary>
/// Grava as tabelas no banco novo com COPY, numa única transação: ou entra tudo,
/// ou nada. Mantém os ids originais, para os links já compartilhados continuarem valendo.
/// </summary>
internal sealed class GravadorDestino(NpgsqlDataSource banco)
{
    /// <summary>Ordem das chaves estrangeiras: quem é referenciado entra primeiro.</summary>
    public static readonly IReadOnlyList<string> OrdemDasTabelas =
    [
        "territorios", "quadras", "enderecos", "responsaveis", "designacoes",
        "territorio_mapa", "ciclos", "historico_casas", "trabalhos", "usuarios",
    ];

    public async Task<IReadOnlyDictionary<string, long>> ContarAsync(CancellationToken ct)
    {
        await using var conexao = await banco.OpenConnectionAsync(ct);
        return await ContarAsync(conexao, ct);
    }

    public async Task<IReadOnlyDictionary<string, long>> GravarAsync(
        IReadOnlyDictionary<string, TabelaBackup> tabelas, CancellationToken ct)
    {
        await using var conexao = await banco.OpenConnectionAsync(ct);
        await using var transacao = await conexao.BeginTransactionAsync(ct);

        foreach (var nome in OrdemDasTabelas)
        {
            if (!tabelas.TryGetValue(nome, out var tabela) || tabela.Linhas.Count == 0)
                continue;

            var colunas = string.Join(", ", tabela.Colunas.Select(c => Normalizador.ColunaDestino(nome, c)));
            await using var escritor = await conexao.BeginTextImportAsync($"copy {nome} ({colunas}) from stdin", ct);
            foreach (var linha in tabela.Linhas)
                await escritor.WriteLineAsync(FormatoCopy.EscreverLinha(linha).AsMemory(), ct);
        }

        var contagens = await ContarAsync(conexao, ct);
        await transacao.CommitAsync(ct);
        return contagens;
    }

    private static async Task<IReadOnlyDictionary<string, long>> ContarAsync(NpgsqlConnection conexao, CancellationToken ct)
    {
        var contagens = new Dictionary<string, long>();
        foreach (var nome in OrdemDasTabelas)
        {
            // Nomes vêm da lista fixa acima, nunca de entrada externa.
            await using var comando = new NpgsqlCommand($"select count(*) from {nome}", conexao);
            contagens[nome] = (long)(await comando.ExecuteScalarAsync(ct))!;
        }

        return contagens;
    }
}

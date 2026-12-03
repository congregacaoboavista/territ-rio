using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Territorios.Importador.Backup;

/// <summary>Uma tabela lida do backup: nomes das colunas e linhas já decodificadas.</summary>
internal sealed record TabelaBackup(string Nome, IReadOnlyList<string> Colunas, List<string?[]> Linhas);

/// <summary>
/// Lê o backup do Supabase (saída do pg_dumpall, opcionalmente em .gz) e extrai só
/// os blocos "COPY public.&lt;tabela&gt; (...) FROM stdin;". Roles, auth, storage e o
/// restante do Supabase são ignorados. Nada do conteúdo é executado como SQL.
/// </summary>
internal static partial class LeitorBackup
{
    private const string FimDoBloco = @"\.";

    [GeneratedRegex(@"^COPY public\.(?<tabela>[a-z_]+) \((?<colunas>[^)]*)\) FROM stdin;$")]
    private static partial Regex InicioDoBloco();

    public static async Task<IReadOnlyDictionary<string, TabelaBackup>> LerAsync(
        string arquivo, IReadOnlySet<string> tabelasDesejadas, CancellationToken ct)
    {
        await using var arquivoStream = File.OpenRead(arquivo);
        Stream conteudo = arquivo.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
            ? new GZipStream(arquivoStream, CompressionMode.Decompress)
            : arquivoStream;
        using var leitor = new StreamReader(conteudo, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        var tabelas = new Dictionary<string, TabelaBackup>();
        TabelaBackup? atual = null;

        while (await leitor.ReadLineAsync(ct) is { } linha)
        {
            if (atual is not null)
            {
                if (linha == FimDoBloco)
                {
                    atual = null;
                    continue;
                }

                var valores = FormatoCopy.LerLinha(linha);
                if (valores.Length != atual.Colunas.Count)
                    throw new InvalidDataException(
                        $"Linha da tabela {atual.Nome} com {valores.Length} colunas; esperado {atual.Colunas.Count}.");
                atual.Linhas.Add(valores);
                continue;
            }

            var inicio = InicioDoBloco().Match(linha);
            if (!inicio.Success || !tabelasDesejadas.Contains(inicio.Groups["tabela"].Value))
                continue;

            var nome = inicio.Groups["tabela"].Value;
            if (tabelas.ContainsKey(nome))
                throw new InvalidDataException($"A tabela {nome} aparece duas vezes no backup.");

            var colunas = inicio.Groups["colunas"].Value
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            atual = new TabelaBackup(nome, colunas, []);
            tabelas.Add(nome, atual);
        }

        if (atual is not null)
            throw new InvalidDataException($"O bloco da tabela {atual.Nome} não termina: o backup parece cortado.");

        return tabelas;
    }
}

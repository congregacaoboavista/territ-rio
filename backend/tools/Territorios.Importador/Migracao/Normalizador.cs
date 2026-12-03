using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Importador.Backup;

namespace Territorios.Importador.Migracao;

/// <summary>
/// Converte os dados do esquema antigo (Supabase) para o novo:
/// senha em texto vira hash, login vai para minúsculas e os status
/// antigos ("false", "Falado", "Cartas") viram livre/falado/cartas/bloqueado.
/// </summary>
internal sealed class Normalizador(ISenhaHasher senhaHasher)
{
    private static readonly Dictionary<string, string> StatusAntigos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["false"] = "livre",
        ["livre"] = "livre",
        ["falado"] = "falado",
        ["cartas"] = "cartas",
        ["bloqueado"] = "bloqueado",
    };

    private static readonly HashSet<string> TiposUsuario = ["admin", "assistente"];
    private static readonly HashSet<string> TiposResponsavel = ["grupo", "dia"];

    public int SenhasVazias { get; private set; }

    /// <summary>Colunas que mudaram de nome no novo esquema.</summary>
    public static string ColunaDestino(string tabela, string coluna) =>
        (tabela, coluna) switch
        {
            ("usuarios", "senha") => "senha_hash",
            _ => coluna,
        };

    public TabelaBackup Normalizar(TabelaBackup tabela)
    {
        switch (tabela.Nome)
        {
            case "usuarios":
                NormalizarUsuarios(tabela);
                break;
            case "enderecos":
                Transformar(tabela, "status", status => NormalizarStatus(status, "enderecos") ?? "livre");
                break;
            case "historico_casas":
                Transformar(tabela, "status", status => NormalizarStatus(status, "historico_casas"));
                break;
            case "responsaveis":
                Transformar(tabela, "tipo", tipo => Validar(tipo?.Trim().ToLowerInvariant() ?? "grupo", TiposResponsavel, "responsaveis.tipo"));
                break;
        }

        return tabela;
    }

    private void NormalizarUsuarios(TabelaBackup tabela)
    {
        var login = Indice(tabela, "login");
        var senha = Indice(tabela, "senha");
        var tipo = Indice(tabela, "tipo");
        var logins = new HashSet<string>(StringComparer.Ordinal);

        foreach (var linha in tabela.Linhas)
        {
            var loginNormalizado = Usuario.NormalizarLogin(linha[login]
                ?? throw new InvalidDataException("Há usuário sem login no backup."));
            if (!logins.Add(loginNormalizado))
                throw new InvalidDataException(
                    "Dois usuários ficam com o mesmo login quando as maiúsculas são ignoradas. Ajuste no backup antes de importar.");
            linha[login] = loginNormalizado;

            var senhaTexto = linha[senha] ?? string.Empty;
            if (senhaTexto.Length == 0)
                SenhasVazias++;
            linha[senha] = senhaHasher.GerarHash(senhaTexto);

            linha[tipo] = Validar(linha[tipo]?.Trim().ToLowerInvariant() ?? "assistente", TiposUsuario, "usuarios.tipo");
        }
    }

    private static string? NormalizarStatus(string? status, string tabela)
    {
        var valor = status?.Trim();
        if (string.IsNullOrEmpty(valor))
            return null;
        return StatusAntigos.TryGetValue(valor, out var novo)
            ? novo
            : throw new InvalidDataException($"Status desconhecido em {tabela}: \"{valor}\".");
    }

    private static string Validar(string valor, HashSet<string> permitidos, string campo) =>
        permitidos.Contains(valor) ? valor : throw new InvalidDataException($"Valor inválido em {campo}: \"{valor}\".");

    private static void Transformar(TabelaBackup tabela, string coluna, Func<string?, string?> transformar)
    {
        var indice = Indice(tabela, coluna);
        foreach (var linha in tabela.Linhas)
            linha[indice] = transformar(linha[indice]);
    }

    private static int Indice(TabelaBackup tabela, string coluna)
    {
        var indice = tabela.Colunas.ToList().IndexOf(coluna);
        return indice >= 0
            ? indice
            : throw new InvalidDataException($"A tabela {tabela.Nome} do backup não tem a coluna {coluna}.");
    }
}

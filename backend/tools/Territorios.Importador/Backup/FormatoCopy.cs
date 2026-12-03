using System.Globalization;
using System.Text;

namespace Territorios.Importador.Backup;

/// <summary>
/// Formato de texto do COPY do PostgreSQL: colunas separadas por TAB, nulo como \N
/// e caracteres especiais escapados com barra invertida.
/// https://www.postgresql.org/docs/current/sql-copy.html#SQL-COPY-FILE-FORMATS
/// </summary>
internal static class FormatoCopy
{
    private const string Nulo = @"\N";

    public static string?[] LerLinha(string linha) =>
        linha.Split('\t').Select(campo => campo == Nulo ? null : Decodificar(campo)).ToArray();

    public static string EscreverLinha(IEnumerable<string?> valores) =>
        string.Join('\t', valores.Select(valor => valor is null ? Nulo : Codificar(valor)));

    private static string Decodificar(string campo)
    {
        if (!campo.Contains('\\'))
            return campo;

        var texto = new StringBuilder(campo.Length);
        for (var i = 0; i < campo.Length; i++)
        {
            var c = campo[i];
            if (c != '\\' || i == campo.Length - 1)
            {
                texto.Append(c);
                continue;
            }

            var proximo = campo[++i];
            switch (proximo)
            {
                case 'b': texto.Append('\b'); break;
                case 'f': texto.Append('\f'); break;
                case 'n': texto.Append('\n'); break;
                case 'r': texto.Append('\r'); break;
                case 't': texto.Append('\t'); break;
                case 'v': texto.Append('\v'); break;
                case 'x' when i + 1 < campo.Length && Uri.IsHexDigit(campo[i + 1]):
                    var tamanhoHex = i + 2 < campo.Length && Uri.IsHexDigit(campo[i + 2]) ? 2 : 1;
                    texto.Append((char)int.Parse(campo.AsSpan(i + 1, tamanhoHex), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += tamanhoHex;
                    break;
                case >= '0' and <= '7':
                    var tamanhoOctal = 1;
                    while (tamanhoOctal < 3 && i + tamanhoOctal < campo.Length && campo[i + tamanhoOctal] is >= '0' and <= '7')
                        tamanhoOctal++;
                    texto.Append((char)Convert.ToInt32(campo.Substring(i, tamanhoOctal), 8));
                    i += tamanhoOctal - 1;
                    break;
                default:
                    texto.Append(proximo); // \\ e qualquer outro caractere escapado viram o próprio caractere
                    break;
            }
        }

        return texto.ToString();
    }

    private static string Codificar(string valor)
    {
        if (valor.AsSpan().IndexOfAny("\\\t\n\r") < 0)
            return valor;

        return valor
            .Replace("\\", @"\\", StringComparison.Ordinal)
            .Replace("\t", @"\t", StringComparison.Ordinal)
            .Replace("\n", @"\n", StringComparison.Ordinal)
            .Replace("\r", @"\r", StringComparison.Ordinal);
    }
}

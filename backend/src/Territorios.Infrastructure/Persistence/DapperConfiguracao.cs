using System.Data;
using System.Globalization;
using Dapper;

namespace Territorios.Infrastructure.Persistence;

internal static class DapperConfiguracao
{
    private static int _configurado;

    public static void Configurar()
    {
        if (Interlocked.Exchange(ref _configurado, 1) == 1)
            return;

        // Colunas snake_case (quadra_id) preenchem propriedades PascalCase (QuadraId).
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new DateOnlyHandler());
    }

    /// <summary>Colunas "date" chegam como DateOnly (sem hora nem fuso).</summary>
    private sealed class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value;
        }

        public override DateOnly Parse(object value) => value switch
        {
            DateOnly data => data,
            DateTime dataHora => DateOnly.FromDateTime(dataHora),
            _ => DateOnly.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture),
        };
    }
}

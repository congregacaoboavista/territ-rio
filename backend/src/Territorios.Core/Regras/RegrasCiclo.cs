using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.Extensions;
using Territorios.Core.ValueObjects;

namespace Territorios.Core.Regras;

/// <summary>Como a situação das casas vira o relatório de um ciclo encerrado.</summary>
public static class RegrasCiclo
{
    /// <summary>Uma casa conta como falada se recebeu visita ou carta e não está bloqueada.</summary>
    public static bool ContaComoFalada(Endereco endereco) =>
        !endereco.EstaBloqueado && endereco.Status is StatusEndereco.Falado or StatusEndereco.Cartas;

    /// <summary>Status que voltam a "livre" quando o ciclo é encerrado. Bloqueios são mantidos.</summary>
    public static readonly IReadOnlyList<StatusEndereco> StatusZeradosNoEncerramento =
        [StatusEndereco.Falado, StatusEndereco.Cartas];

    public static TotaisCiclo Totalizar(IReadOnlyCollection<Endereco> enderecos)
    {
        var bloqueados = enderecos.Count(e => e.EstaBloqueado);
        var falados = enderecos.Count(e => !e.EstaBloqueado && e.Status == StatusEndereco.Falado);
        var cartas = enderecos.Count(e => !e.EstaBloqueado && e.Status == StatusEndereco.Cartas);
        var naoFalados = enderecos.Count - bloqueados - falados - cartas;

        return new TotaisCiclo(enderecos.Count, falados, cartas, bloqueados, naoFalados);
    }

    public static HistoricoCasa FotografarCasa(Guid cicloId, EnderecoLocalizado casa) => new()
    {
        Id = Guid.NewGuid(),
        CicloId = cicloId,
        EnderecoId = casa.Endereco.Id,
        TerritorioNome = casa.TerritorioNome,
        QuadraNome = casa.QuadraNome,
        Rua = casa.Endereco.Rua,
        Numero = casa.Endereco.Numero,
        Status = casa.Endereco.EstaBloqueado ? StatusEndereco.Bloqueado.ParaCodigo() : casa.Endereco.Status.ParaCodigo(),
        Falado = ContaComoFalada(casa.Endereco),
        DataVisita = casa.Endereco.DataVisita,
    };
}

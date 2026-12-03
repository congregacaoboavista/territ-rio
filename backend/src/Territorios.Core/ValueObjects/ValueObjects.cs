using Territorios.Core.Entities;

namespace Territorios.Core.ValueObjects;

/// <summary>Casa acompanhada dos nomes da quadra e do território a que pertence.</summary>
public sealed record EnderecoLocalizado(Endereco Endereco, string? QuadraNome, string? TerritorioNome);

/// <summary>Linha da view casas_nunca_faladas: quantos ciclos uma casa passou sem ser falada.</summary>
public sealed class EstatisticaCasa
{
    public Guid EnderecoId { get; set; }
    public string? TerritorioNome { get; set; }
    public string? QuadraNome { get; set; }
    public string? Rua { get; set; }
    public string? Numero { get; set; }
    public long CiclosRegistrados { get; set; }
    public long CiclosFalados { get; set; }
    public long CiclosSemFalar { get; set; }
    public decimal? PctSemFalar { get; set; }
    public DateOnly? UltimaVezFalado { get; set; }
}

/// <summary>Totais de um ciclo calculados a partir da situação das casas.</summary>
public sealed record TotaisCiclo(int Casas, int Falados, int Cartas, int Bloqueados, int NaoFalados);

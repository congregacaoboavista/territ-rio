namespace Territorios.Core.Entities;

/// <summary>Território (tabela territorios).</summary>
public sealed class Territorio
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Bairro { get; set; }
}

/// <summary>Quadra de um território (tabela quadras).</summary>
public sealed class Quadra
{
    public Guid Id { get; set; }
    public Guid? TerritorioId { get; set; }
    public string Nome { get; set; } = string.Empty;
}

/// <summary>Posição de um território sobre a imagem do mapa, em porcentagem (tabela territorio_mapa).</summary>
public sealed class TerritorioMapa
{
    public Guid TerritorioId { get; set; }
    public decimal X { get; set; }
    public decimal Y { get; set; }
    public decimal W { get; set; }
    public decimal H { get; set; }
    public DateTime AtualizadoEm { get; set; }
}

namespace Territorios.Core.Entities;

/// <summary>Ciclo encerrado: totais da congregação no momento do reset (tabela ciclos).</summary>
public sealed class Ciclo
{
    public Guid Id { get; set; }
    public string? Nome { get; set; }
    public DateOnly? DataInicio { get; set; }
    public DateTime DataReset { get; set; }
    public int TotalCasas { get; set; }
    public int TotalFalados { get; set; }
    public int TotalCartas { get; set; }
    public int TotalNaoFalados { get; set; }
    public int TotalBloqueados { get; set; }
    public string? Observacao { get; set; }
}

/// <summary>Situação de uma casa no momento em que o ciclo foi encerrado (tabela historico_casas).</summary>
public sealed class HistoricoCasa
{
    public Guid Id { get; set; }
    public Guid CicloId { get; set; }
    public Guid? EnderecoId { get; set; }
    public string? TerritorioNome { get; set; }
    public string? QuadraNome { get; set; }
    public string? Rua { get; set; }
    public string? Numero { get; set; }
    public string? Status { get; set; }
    public bool Falado { get; set; }
    public DateOnly? DataVisita { get; set; }
}

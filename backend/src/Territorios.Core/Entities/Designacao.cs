using Territorios.Core.Enums;

namespace Territorios.Core.Entities;

/// <summary>Grupo de campo ou dirigente de um dia fixo (tabela responsaveis).</summary>
public sealed class Responsavel
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public TipoResponsavel Tipo { get; set; }
    public string Cor { get; set; } = "#0A4D3C";
    public int Ordem { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    /// <summary>0 = domingo ... 6 = sábado. Nulo para grupos.</summary>
    public short? DiaSemana { get; set; }
}

/// <summary>
/// Entrega de um território a um responsável (tabela designacoes).
/// Os nomes e a cor são copiados para o histórico continuar legível mesmo
/// se o responsável for renomeado ou apagado.
/// </summary>
public sealed class Designacao
{
    public Guid Id { get; set; }
    public Guid TerritorioId { get; set; }
    public Guid? ResponsavelId { get; set; }
    public string TerritorioNome { get; set; } = string.Empty;
    public string ResponsavelNome { get; set; } = string.Empty;
    public string? ResponsavelCor { get; set; }
    public DateOnly DataDesignacao { get; set; }
    public DateOnly? DataDevolucao { get; set; }
    public string? Observacao { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool EstaAberta => DataDevolucao is null;
}

/// <summary>Registro de que um responsável trabalhou uma quadra num dia (tabela trabalhos).</summary>
public sealed class Trabalho
{
    public Guid Id { get; set; }
    public Guid TerritorioId { get; set; }
    public Guid QuadraId { get; set; }
    public Guid? ResponsavelId { get; set; }
    public Guid? DesignacaoId { get; set; }
    public string TerritorioNome { get; set; } = string.Empty;
    public string QuadraNome { get; set; } = string.Empty;
    public string ResponsavelNome { get; set; } = string.Empty;
    public string? ResponsavelCor { get; set; }
    public DateOnly Data { get; set; }
    public string? Observacao { get; set; }
    public DateTime CreatedAt { get; set; }
}

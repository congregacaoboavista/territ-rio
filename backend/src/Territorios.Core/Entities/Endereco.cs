using Territorios.Core.Enums;

namespace Territorios.Core.Entities;

/// <summary>Casa de uma quadra (tabela enderecos).</summary>
public sealed class Endereco
{
    public Guid Id { get; set; }
    public Guid? QuadraId { get; set; }
    public string Rua { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public StatusEndereco Status { get; set; }
    public DateOnly? DataVisita { get; set; }

    /// <summary>"Não Visitar" definido pela administração.</summary>
    public bool IsBloqueado { get; set; }

    public long OrdemRua { get; set; }
    public int Ordem { get; set; }

    /// <summary>Bloqueada por qualquer um dos dois caminhos (status ou marcação da administração).</summary>
    public bool EstaBloqueado => Status == StatusEndereco.Bloqueado || IsBloqueado;
}

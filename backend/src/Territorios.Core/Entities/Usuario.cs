using Territorios.Core.Enums;

namespace Territorios.Core.Entities;

/// <summary>Usuário do painel (tabela usuarios). A senha só existe como hash.</summary>
public sealed class Usuario
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public TipoUsuario Tipo { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool EhAdmin => Tipo == TipoUsuario.Admin;

    /// <summary>Login é guardado sempre em minúsculas e sem espaços nas pontas.</summary>
    public static string NormalizarLogin(string login) => login.Trim().ToLowerInvariant();
}

namespace Territorios.Core.Enums;

/// <summary>Papel de quem entra no painel. Visitantes (publicadores) não têm usuário.</summary>
public enum TipoUsuario
{
    Assistente,
    Admin,
}

/// <summary>Situação de uma casa no ciclo atual.</summary>
public enum StatusEndereco
{
    Livre,
    Falado,
    Cartas,
    Bloqueado,
}

/// <summary>Responsável por um grupo de campo ou por um dia fixo da semana.</summary>
public enum TipoResponsavel
{
    Grupo,
    Dia,
}

namespace Territorios.Shared.Constants;

/// <summary>Papéis gravados no claim de papel do cookie de sessão.</summary>
public static class Papeis
{
    public const string Admin = "admin";
    public const string Assistente = "assistente";

    /// <summary>Expressão usada para validar o tipo de usuário recebido.</summary>
    public const string Padrao = "^(admin|assistente)$";
}

/// <summary>Políticas de autorização da API.</summary>
public static class Politicas
{
    /// <summary>Qualquer usuário do painel (admin ou assistente).</summary>
    public const string Logado = "Logado";

    /// <summary>Somente administradores.</summary>
    public const string Admin = "Admin";
}

/// <summary>Valores aceitos no campo "status" de uma casa.</summary>
public static class StatusEnderecoValores
{
    public const string Livre = "livre";
    public const string Falado = "falado";
    public const string Cartas = "cartas";
    public const string Bloqueado = "bloqueado";

    /// <summary>Expressão usada para validar o status recebido.</summary>
    public const string Padrao = "^(livre|falado|cartas|bloqueado)$";
}

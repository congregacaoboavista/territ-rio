using Territorios.Core.Enums;

namespace Territorios.Core.Extensions;

/// <summary>
/// Código em texto de cada enum. É o mesmo valor gravado no banco e trafegado
/// na API, então existe um único lugar que define essa correspondência.
/// </summary>
public static class CodigosExtensions
{
    public static string ParaCodigo(this TipoUsuario tipo) => tipo switch
    {
        TipoUsuario.Admin => "admin",
        TipoUsuario.Assistente => "assistente",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null),
    };

    public static string ParaCodigo(this StatusEndereco status) => status switch
    {
        StatusEndereco.Livre => "livre",
        StatusEndereco.Falado => "falado",
        StatusEndereco.Cartas => "cartas",
        StatusEndereco.Bloqueado => "bloqueado",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static string ParaCodigo(this TipoResponsavel tipo) => tipo switch
    {
        TipoResponsavel.Grupo => "grupo",
        TipoResponsavel.Dia => "dia",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null),
    };

    public static bool TentarConverterTipoUsuario(string? codigo, out TipoUsuario tipo)
    {
        switch (codigo?.Trim().ToLowerInvariant())
        {
            case "admin": tipo = TipoUsuario.Admin; return true;
            case "assistente": tipo = TipoUsuario.Assistente; return true;
            default: tipo = default; return false;
        }
    }

    public static bool TentarConverterStatus(string? codigo, out StatusEndereco status)
    {
        switch (codigo?.Trim().ToLowerInvariant())
        {
            case "livre": status = StatusEndereco.Livre; return true;
            case "falado": status = StatusEndereco.Falado; return true;
            case "cartas": status = StatusEndereco.Cartas; return true;
            case "bloqueado": status = StatusEndereco.Bloqueado; return true;
            default: status = default; return false;
        }
    }
}

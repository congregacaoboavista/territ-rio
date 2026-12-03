using System.Security.Claims;
using Territorios.Application.Abstractions;
using Territorios.Shared.Constants;
using Territorios.Shared.Responses;

namespace Territorios.Api.Authorization;

/// <summary>Monta e lê os dados do usuário guardados no cookie de sessão.</summary>
internal static class SessaoUsuario
{
    private const string ClaimLogin = "login";

    public static ClaimsPrincipal CriarPrincipal(UsuarioSessaoResponse usuario, string esquema)
    {
        var identidade = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nome),
            new Claim(ClaimTypes.Role, usuario.Tipo),
            new Claim(ClaimLogin, usuario.Login),
        ], esquema);

        return new ClaimsPrincipal(identidade);
    }

    public static Guid? ObterId(ClaimsPrincipal? principal) =>
        Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string? ObterTipo(ClaimsPrincipal? principal) => principal?.FindFirstValue(ClaimTypes.Role);

    public static UsuarioSessaoResponse? ObterUsuario(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true || ObterId(principal) is not { } id)
            return null;

        return new UsuarioSessaoResponse(
            id,
            principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            principal.FindFirstValue(ClaimLogin) ?? string.Empty,
            ObterTipo(principal) ?? string.Empty);
    }
}

/// <summary>Usuário da requisição atual, lido do cookie de sessão.</summary>
internal sealed class UsuarioAtualHttp(IHttpContextAccessor acessor) : IUsuarioAtual
{
    private ClaimsPrincipal? Principal => acessor.HttpContext?.User;

    public Guid? Id => Autenticado ? SessaoUsuario.ObterId(Principal) : null;

    public bool Autenticado => Principal?.Identity?.IsAuthenticated == true;

    public bool EhAdmin => Autenticado && Principal!.IsInRole(Papeis.Admin);
}

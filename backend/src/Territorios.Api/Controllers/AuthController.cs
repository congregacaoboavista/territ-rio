using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Territorios.Api.Authorization;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Acesso;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    /// <summary>Indica se o sistema ainda não tem usuários (tela de primeiro acesso).</summary>
    [HttpGet("situacao")]
    public async Task<SituacaoAcessoResponse> Situacao(CancellationToken ct) => await auth.ObterSituacaoAsync(ct);

    /// <summary>Usuário logado neste navegador, se houver.</summary>
    [HttpGet("eu")]
    public SessaoResponse Eu()
    {
        var usuario = SessaoUsuario.ObterUsuario(User);
        return new SessaoResponse(usuario is not null, usuario);
    }

    [HttpPost("entrar")]
    [EnableRateLimiting(PoliticasLimite.Login)]
    public async Task<IActionResult> Entrar(EntrarRequest request, CancellationToken ct)
    {
        var resultado = await auth.EntrarAsync(request, ct);
        if (resultado.Sucesso)
            await CriarSessaoAsync(resultado.Valor!);
        return this.ParaResposta(resultado);
    }

    [HttpPost("primeiro-admin")]
    [EnableRateLimiting(PoliticasLimite.Login)]
    public async Task<IActionResult> CriarPrimeiroAdmin(CriarPrimeiroAdminRequest request, CancellationToken ct)
    {
        var resultado = await auth.CriarPrimeiroAdminAsync(request, ct);
        if (resultado.Sucesso)
            await CriarSessaoAsync(resultado.Valor!);
        return this.ParaRespostaCriada(resultado);
    }

    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private Task CriarSessaoAsync(UsuarioSessaoResponse usuario) =>
        HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            SessaoUsuario.CriarPrincipal(usuario, CookieAuthenticationDefaults.AuthenticationScheme),
            new AuthenticationProperties { IsPersistent = true });
}

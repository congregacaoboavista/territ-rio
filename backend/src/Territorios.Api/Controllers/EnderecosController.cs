using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Enderecos;
using Territorios.Shared.Constants;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/enderecos")]
// A classe exige login; cada ação de admin declara isso. (Dois [Authorize] se somam:
// um "Logado" no método não afrouxa um "Admin" na classe.)
[Authorize(Policy = Politicas.Logado)]
public sealed class EnderecosController(IEnderecoService enderecos) : ControllerBase
{
    /// <summary>Todas as casas com quadra e território (painel).</summary>
    [HttpGet]
    public async Task<IReadOnlyList<EnderecoPainelResponse>> Listar(CancellationToken ct) =>
        await enderecos.ListarPainelAsync(ct);

    /// <summary>
    /// Marca uma casa. Aberto ao publicador sem login (só para casas livres);
    /// desmarcar ou trocar a marcação exige administrador.
    /// </summary>
    [HttpPut("{id:guid}/status")]
    [AllowAnonymous]
    [EnableRateLimiting(PoliticasLimite.Marcacao)]
    public async Task<IActionResult> AlterarStatus(Guid id, AlterarStatusRequest request, CancellationToken ct) =>
        this.ParaResposta(await enderecos.AlterarStatusAsync(id, request, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Editar(Guid id, EditarEnderecoRequest request, CancellationToken ct) =>
        this.ParaResposta(await enderecos.EditarAsync(id, request, ct));

    [HttpPost("{id:guid}/bloquear")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Bloquear(Guid id, CancellationToken ct) =>
        this.ParaResposta(await enderecos.BloquearAsync(id, ct));

    /// <summary>Tira o bloqueio e deixa a casa livre (usado também no "Reativar" do painel).</summary>
    [HttpPost("{id:guid}/liberar")]
    public async Task<IActionResult> Liberar(Guid id, CancellationToken ct) =>
        this.ParaResposta(await enderecos.LiberarAsync(id, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct) =>
        this.ParaResposta(await enderecos.ExcluirAsync(id, ct));
}

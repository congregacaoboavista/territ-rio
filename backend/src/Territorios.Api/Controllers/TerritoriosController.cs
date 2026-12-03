using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Territorios;
using Territorios.Shared.Constants;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/territorios")]
[Authorize(Policy = Politicas.Logado)]
public sealed class TerritoriosController(ITerritorioService territorios) : ControllerBase
{
    /// <summary>Tela inicial: territórios com quadras e situação das casas.</summary>
    [HttpGet("resumo")]
    [AllowAnonymous]
    public async Task<IReadOnlyList<TerritorioResumoResponse>> ListarResumo(CancellationToken ct) =>
        await territorios.ListarResumoAsync(ct);

    [HttpGet("{id:guid}/resumo")]
    [AllowAnonymous]
    public async Task<IActionResult> ObterResumo(Guid id, CancellationToken ct) =>
        this.ParaResposta(await territorios.ObterResumoAsync(id, ct));

    [HttpGet]
    public async Task<IReadOnlyList<TerritorioResponse>> Listar(CancellationToken ct) => await territorios.ListarAsync(ct);

    [HttpPost]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Criar(SalvarTerritorioRequest request, CancellationToken ct) =>
        this.ParaRespostaCriada(await territorios.CriarAsync(request, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Atualizar(Guid id, SalvarTerritorioRequest request, CancellationToken ct) =>
        this.ParaResposta(await territorios.AtualizarAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct) =>
        this.ParaResposta(await territorios.ExcluirAsync(id, ct));
}

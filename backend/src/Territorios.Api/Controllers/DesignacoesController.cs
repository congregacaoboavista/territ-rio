using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Designacoes;
using Territorios.Shared.Constants;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/designacoes")]
[Authorize(Policy = Politicas.Logado)]
public sealed class DesignacoesController(IDesignacaoService designacoes) : ControllerBase
{
    /// <summary>Territórios, quadras, responsáveis ativos, designações e posições do mapa.</summary>
    [HttpGet("painel")]
    public async Task<PainelDesignacoesResponse> Painel(CancellationToken ct) => await designacoes.ObterPainelAsync(ct);

    [HttpPost]
    public async Task<IActionResult> Designar(DesignarRequest request, CancellationToken ct) =>
        this.ParaRespostaCriada(await designacoes.DesignarAsync(request, ct));

    [HttpPost("{id:guid}/devolver")]
    public async Task<IActionResult> Devolver(Guid id, CancellationToken ct) =>
        this.ParaResposta(await designacoes.DevolverAsync(id, ct));

    [HttpPost("devolver-todas")]
    public async Task<QuantidadeResponse> DevolverTodas(CancellationToken ct) => await designacoes.DevolverTodasAsync(ct);

    [HttpDelete("abertas")]
    public async Task<QuantidadeResponse> ExcluirAbertas(CancellationToken ct) => await designacoes.ExcluirAbertasAsync(ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct) =>
        this.ParaResposta(await designacoes.ExcluirAsync(id, ct));

    /// <summary>Salva a calibração: posição de cada território sobre o mapa.</summary>
    [HttpPut("mapa")]
    public async Task<IActionResult> SalvarMapa(SalvarMapaRequest request, CancellationToken ct) =>
        this.ParaResposta(await designacoes.SalvarMapaAsync(request, ct));
}

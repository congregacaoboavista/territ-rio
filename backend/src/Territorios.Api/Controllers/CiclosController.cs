using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Ciclos;
using Territorios.Shared.Constants;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/ciclos")]
[Authorize(Policy = Politicas.Logado)]
public sealed class CiclosController(ICicloService ciclos) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<CicloResponse>> Listar(CancellationToken ct) => await ciclos.ListarAsync(ct);

    /// <summary>Casas que mais passam ciclos sem ser faladas.</summary>
    [HttpGet("estatisticas-casas")]
    public async Task<IReadOnlyList<EstatisticaCasaResponse>> EstatisticasCasas(CancellationToken ct) =>
        await ciclos.ListarEstatisticasCasasAsync(ct);

    [HttpGet("{id:guid}/nao-faladas")]
    public async Task<IActionResult> NaoFaladas(Guid id, CancellationToken ct) =>
        this.ParaResposta(await ciclos.ListarNaoFaladasAsync(id, ct));

    /// <summary>Guarda a foto das casas e zera as visitadas (bloqueios são mantidos).</summary>
    [HttpPost("encerrar")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<EncerramentoCicloResponse> Encerrar(CancellationToken ct) => await ciclos.EncerrarAsync(ct);
}

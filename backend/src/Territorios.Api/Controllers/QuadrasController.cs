using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Enderecos;
using Territorios.Application.Services.Quadras;
using Territorios.Shared.Constants;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/quadras")]
[Authorize(Policy = Politicas.Logado)]
public sealed class QuadrasController(IQuadraService quadras, IEnderecoService enderecos) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<QuadraResponse>> Listar(CancellationToken ct) => await quadras.ListarAsync(ct);

    /// <summary>Tela da quadra (pública): quadra, território e casas.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct) =>
        this.ParaResposta(await quadras.ObterDetalheAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Criar(CriarQuadraRequest request, CancellationToken ct) =>
        this.ParaRespostaCriada(await quadras.CriarAsync(request, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Renomear(Guid id, RenomearQuadraRequest request, CancellationToken ct) =>
        this.ParaResposta(await quadras.RenomearAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct) =>
        this.ParaResposta(await quadras.ExcluirAsync(id, ct));

    /// <summary>Adiciona casas numa rua da quadra (nova ou existente).</summary>
    [HttpPost("{id:guid}/enderecos")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> AdicionarCasas(Guid id, AdicionarCasasRequest request, CancellationToken ct) =>
        this.ParaRespostaCriada(await enderecos.AdicionarCasasAsync(id, request, ct));

    [HttpPut("{id:guid}/ruas")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> RenomearRua(Guid id, RenomearRuaRequest request, CancellationToken ct) =>
        this.ParaResposta(await enderecos.RenomearRuaAsync(id, request, ct));

    [HttpDelete("{id:guid}/ruas")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> ExcluirRua(Guid id, [FromQuery] string nome, CancellationToken ct) =>
        this.ParaResposta(await enderecos.ExcluirRuaAsync(id, nome, ct));

    [HttpPut("{id:guid}/ordem-ruas")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> ReordenarRuas(Guid id, OrdemRuasRequest request, CancellationToken ct) =>
        this.ParaResposta(await enderecos.ReordenarRuasAsync(id, request, ct));

    [HttpPut("{id:guid}/ordem-casas")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> ReordenarCasas(Guid id, OrdemCasasRequest request, CancellationToken ct) =>
        this.ParaResposta(await enderecos.ReordenarCasasAsync(id, request, ct));
}

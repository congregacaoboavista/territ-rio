using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Gerenciamento;
using Territorios.Application.Services.Responsaveis;
using Territorios.Shared.Constants;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/gerenciamento")]
[Authorize(Policy = Politicas.Logado)]
public sealed class GerenciamentoController(IGerenciamentoService gerenciamento) : ControllerBase
{
    /// <summary>Dados da grade: territórios, quadras, responsáveis, trabalhos, último reset e progresso.</summary>
    [HttpGet]
    public async Task<PainelGerenciamentoResponse> Painel(CancellationToken ct) => await gerenciamento.ObterPainelAsync(ct);

    [HttpPost("trabalhos")]
    public async Task<IActionResult> RegistrarTrabalhos(RegistrarTrabalhosRequest request, CancellationToken ct) =>
        this.ParaResposta(await gerenciamento.RegistrarTrabalhosAsync(request, ct));

    [HttpDelete("trabalhos/{id:guid}")]
    public async Task<IActionResult> ExcluirTrabalho(Guid id, CancellationToken ct) =>
        this.ParaResposta(await gerenciamento.ExcluirTrabalhoAsync(id, ct));
}

[ApiController]
[Route("api/responsaveis")]
[Authorize(Policy = Politicas.Logado)]
public sealed class ResponsaveisController(IResponsavelService responsaveis) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar(SalvarResponsavelRequest request, CancellationToken ct) =>
        this.ParaRespostaCriada(await responsaveis.CriarAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, SalvarResponsavelRequest request, CancellationToken ct) =>
        this.ParaResposta(await responsaveis.AtualizarAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct) =>
        this.ParaResposta(await responsaveis.ExcluirAsync(id, ct));
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Territorios.Api.Extensions;
using Territorios.Application.Services.Usuarios;
using Territorios.Shared.Constants;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = Politicas.Admin)]
public sealed class UsuariosController(IUsuarioService usuarios) : ControllerBase
{
    /// <summary>Lista os usuários. Nunca devolve senha nem hash.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<UsuarioResponse>> Listar(CancellationToken ct) => await usuarios.ListarAsync(ct);

    [HttpPost]
    public async Task<IActionResult> Criar(CriarUsuarioRequest request, CancellationToken ct) =>
        this.ParaRespostaCriada(await usuarios.CriarAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, AtualizarUsuarioRequest request, CancellationToken ct) =>
        this.ParaResposta(await usuarios.AtualizarAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct) =>
        this.ParaResposta(await usuarios.ExcluirAsync(id, ct));
}

using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Quadras;

public interface IQuadraService
{
    Task<IReadOnlyList<QuadraResponse>> ListarAsync(CancellationToken ct);

    /// <summary>Quadra com território e casas (tela da quadra, pública).</summary>
    Task<Resultado<QuadraDetalheResponse>> ObterDetalheAsync(Guid id, CancellationToken ct);

    Task<Resultado<IdResponse>> CriarAsync(CriarQuadraRequest request, CancellationToken ct);
    Task<Resultado> RenomearAsync(Guid id, RenomearQuadraRequest request, CancellationToken ct);
    Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct);
}

internal sealed class QuadraService(
    IQuadraRepository quadras,
    ITerritorioRepository territorios,
    IEnderecoRepository enderecos) : IQuadraService
{
    public async Task<IReadOnlyList<QuadraResponse>> ListarAsync(CancellationToken ct) =>
        (await quadras.ListarAsync(ct)).Mapear(q => q.ParaResponse());

    public async Task<Resultado<QuadraDetalheResponse>> ObterDetalheAsync(Guid id, CancellationToken ct)
    {
        var quadra = await quadras.ObterPorIdAsync(id, ct);
        if (quadra is null)
            return Erro.NaoEncontrado(CodigosErro.QuadraNaoEncontrada, "Quadra não encontrada.");

        var territorio = quadra.TerritorioId is { } territorioId
            ? await territorios.ObterPorIdAsync(territorioId, ct)
            : null;
        var casas = await enderecos.ListarPorQuadraAsync(id, ct);

        return new QuadraDetalheResponse(
            quadra.Id, quadra.Nome, quadra.TerritorioId, territorio?.ParaResponse(), casas.Mapear(e => e.ParaResponse()));
    }

    public async Task<Resultado<IdResponse>> CriarAsync(CriarQuadraRequest request, CancellationToken ct)
    {
        if (await territorios.ObterPorIdAsync(request.TerritorioId, ct) is null)
            return Erro.NaoEncontrado(CodigosErro.TerritorioNaoEncontrado, "Território não encontrado.");

        var quadra = new Quadra { Id = Guid.NewGuid(), TerritorioId = request.TerritorioId, Nome = request.Nome.Trim() };
        await quadras.InserirAsync(quadra, ct);
        return new IdResponse(quadra.Id);
    }

    public async Task<Resultado> RenomearAsync(Guid id, RenomearQuadraRequest request, CancellationToken ct) =>
        await quadras.RenomearAsync(id, request.Nome.Trim(), ct)
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.QuadraNaoEncontrada, "Quadra não encontrada.");

    public async Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct) =>
        await quadras.ExcluirAsync(id, ct)
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.QuadraNaoEncontrada, "Quadra não encontrada.");
}

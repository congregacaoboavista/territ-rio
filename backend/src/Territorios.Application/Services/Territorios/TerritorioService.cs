using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Territorios;

public interface ITerritorioService
{
    /// <summary>Todos os territórios com quadras e a situação das casas (tela inicial).</summary>
    Task<IReadOnlyList<TerritorioResumoResponse>> ListarResumoAsync(CancellationToken ct);

    Task<Resultado<TerritorioResumoResponse>> ObterResumoAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TerritorioResponse>> ListarAsync(CancellationToken ct);
    Task<Resultado<IdResponse>> CriarAsync(SalvarTerritorioRequest request, CancellationToken ct);
    Task<Resultado> AtualizarAsync(Guid id, SalvarTerritorioRequest request, CancellationToken ct);
    Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct);
}

internal sealed class TerritorioService(
    ITerritorioRepository territorios,
    IQuadraRepository quadras,
    IEnderecoRepository enderecos) : ITerritorioService
{
    public async Task<IReadOnlyList<TerritorioResumoResponse>> ListarResumoAsync(CancellationToken ct)
    {
        var listaTerritorios = await territorios.ListarAsync(ct);
        var quadrasPorTerritorio = (await quadras.ListarAsync(ct)).ToLookup(q => q.TerritorioId);
        var casasPorQuadra = (await enderecos.ListarAsync(ct)).ToLookup(e => e.QuadraId);

        return listaTerritorios
            .Select(t => MontarResumo(t, quadrasPorTerritorio[t.Id], casasPorQuadra))
            .ToList();
    }

    public async Task<Resultado<TerritorioResumoResponse>> ObterResumoAsync(Guid id, CancellationToken ct)
    {
        var territorio = await territorios.ObterPorIdAsync(id, ct);
        if (territorio is null)
            return Erro.NaoEncontrado(CodigosErro.TerritorioNaoEncontrado, "Território não encontrado.");

        var suasQuadras = await quadras.ListarPorTerritorioAsync(id, ct);
        var casasPorQuadra = (await enderecos.ListarPorTerritorioAsync(id, ct)).ToLookup(e => e.QuadraId);
        return MontarResumo(territorio, suasQuadras, casasPorQuadra);
    }

    public async Task<IReadOnlyList<TerritorioResponse>> ListarAsync(CancellationToken ct) =>
        (await territorios.ListarAsync(ct)).Mapear(t => t.ParaResponse());

    public async Task<Resultado<IdResponse>> CriarAsync(SalvarTerritorioRequest request, CancellationToken ct)
    {
        var territorio = new Territorio
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome.Trim(),
            Bairro = Limpar(request.Bairro),
        };

        await territorios.InserirAsync(territorio, ct);
        return new IdResponse(territorio.Id);
    }

    public async Task<Resultado> AtualizarAsync(Guid id, SalvarTerritorioRequest request, CancellationToken ct)
    {
        var territorio = new Territorio { Id = id, Nome = request.Nome.Trim(), Bairro = Limpar(request.Bairro) };
        return await territorios.AtualizarAsync(territorio, ct)
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.TerritorioNaoEncontrado, "Território não encontrado.");
    }

    public async Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct) =>
        await territorios.ExcluirAsync(id, ct)
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.TerritorioNaoEncontrado, "Território não encontrado.");

    private static TerritorioResumoResponse MontarResumo(
        Territorio territorio, IEnumerable<Quadra> suasQuadras, ILookup<Guid?, Endereco> casasPorQuadra) =>
        new(territorio.Id, territorio.Nome, territorio.Bairro,
            suasQuadras
                .Select(q => new QuadraResumoResponse(q.Id, q.Nome, casasPorQuadra[q.Id].Mapear(e => e.ParaSituacao())))
                .ToList());

    private static string? Limpar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}

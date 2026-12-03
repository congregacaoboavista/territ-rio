using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Gerenciamento;

public interface IGerenciamentoService
{
    /// <summary>Tudo que a grade do Gerenciamento precisa em uma chamada.</summary>
    Task<PainelGerenciamentoResponse> ObterPainelAsync(CancellationToken ct);

    Task<Resultado<QuantidadeResponse>> RegistrarTrabalhosAsync(RegistrarTrabalhosRequest request, CancellationToken ct);
    Task<Resultado> ExcluirTrabalhoAsync(Guid id, CancellationToken ct);
}

internal sealed class GerenciamentoService(
    ITerritorioRepository territorios,
    IQuadraRepository quadras,
    IResponsavelRepository responsaveis,
    ITrabalhoRepository trabalhos,
    ICicloRepository ciclos,
    IEnderecoRepository enderecos,
    IUnitOfWork unitOfWork) : IGerenciamentoService
{
    public async Task<PainelGerenciamentoResponse> ObterPainelAsync(CancellationToken ct)
    {
        var listaTerritorios = await territorios.ListarAsync(ct);
        var listaQuadras = await quadras.ListarAsync(ct);
        var todos = await responsaveis.ListarAsync(somenteAtivos: false, ct);
        var listaTrabalhos = await trabalhos.ListarAsync(ct);
        var ultimoReset = await ciclos.ObterDataUltimoResetAsync(ct);
        var casas = await enderecos.ListarAsync(ct);

        return new PainelGerenciamentoResponse(
            listaTerritorios.Mapear(t => t.ParaResponse()),
            listaQuadras.Mapear(q => q.ParaResponse()),
            todos.Mapear(r => r.ParaResponse()),
            listaTrabalhos.Mapear(t => t.ParaResponse()),
            ultimoReset,
            casas.Mapear(e => e.ParaProgresso()));
    }

    public async Task<Resultado<QuantidadeResponse>> RegistrarTrabalhosAsync(RegistrarTrabalhosRequest request, CancellationToken ct)
    {
        var quadrasPorId = (await quadras.ListarAsync(ct)).ToDictionary(q => q.Id);
        var territoriosPorId = (await territorios.ListarAsync(ct)).ToDictionary(t => t.Id);
        var responsaveisPorId = (await responsaveis.ListarAsync(somenteAtivos: false, ct)).ToDictionary(r => r.Id);

        var novos = new List<Trabalho>(request.Itens.Count);
        foreach (var item in request.Itens)
        {
            if (!quadrasPorId.TryGetValue(item.QuadraId, out var quadra)
                || quadra.TerritorioId is not { } territorioId
                || !territoriosPorId.TryGetValue(territorioId, out var territorio))
                return Erro.NaoEncontrado(CodigosErro.QuadraNaoEncontrada, "Quadra não encontrada.");

            if (!responsaveisPorId.TryGetValue(item.ResponsavelId, out var responsavel))
                return Erro.NaoEncontrado(CodigosErro.ResponsavelNaoEncontrado, "Responsável não encontrado.");

            novos.Add(new Trabalho
            {
                Id = Guid.NewGuid(),
                TerritorioId = territorio.Id,
                QuadraId = quadra.Id,
                ResponsavelId = responsavel.Id,
                TerritorioNome = territorio.Nome,
                QuadraNome = quadra.Nome,
                ResponsavelNome = responsavel.Nome,
                ResponsavelCor = responsavel.Cor,
                Data = item.Data,
            });
        }

        // Uma transação: ou todos os registros da grade entram, ou nenhum.
        await using var transacao = await unitOfWork.IniciarTransacaoAsync(ct);
        var inseridos = await trabalhos.InserirIgnorandoRepetidosAsync(novos, ct);
        await transacao.ConfirmarAsync(ct);
        return new QuantidadeResponse(inseridos);
    }

    public async Task<Resultado> ExcluirTrabalhoAsync(Guid id, CancellationToken ct) =>
        await trabalhos.ExcluirAsync(id, ct)
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.TrabalhoNaoEncontrado, "Registro não encontrado.");
}

using Microsoft.Extensions.Logging;
using Territorios.Application.Abstractions;
using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Designacoes;

public interface IDesignacaoService
{
    Task<PainelDesignacoesResponse> ObterPainelAsync(CancellationToken ct);

    /// <summary>Entrega o território e lança o trabalho de cada quadra dele na grade do Gerenciamento.</summary>
    Task<Resultado<DesignacaoCriadaResponse>> DesignarAsync(DesignarRequest request, CancellationToken ct);

    Task<Resultado> DevolverAsync(Guid id, CancellationToken ct);
    Task<QuantidadeResponse> DevolverTodasAsync(CancellationToken ct);
    Task<QuantidadeResponse> ExcluirAbertasAsync(CancellationToken ct);
    Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct);
    Task<Resultado> SalvarMapaAsync(SalvarMapaRequest request, CancellationToken ct);
}

internal sealed class DesignacaoService(
    IDesignacaoRepository designacoes,
    ITerritorioRepository territorios,
    IQuadraRepository quadras,
    IResponsavelRepository responsaveis,
    ITrabalhoRepository trabalhos,
    ITerritorioMapaRepository mapa,
    IUnitOfWork unitOfWork,
    IRelogio relogio,
    ILogger<DesignacaoService> logger) : IDesignacaoService
{
    private static readonly Erro JaDesignado = Erro.Conflito(CodigosErro.TerritorioJaDesignado,
        "Este território já está designado para alguém. Devolva primeiro para designar de novo.");

    public async Task<PainelDesignacoesResponse> ObterPainelAsync(CancellationToken ct)
    {
        var listaTerritorios = await territorios.ListarAsync(ct);
        var listaQuadras = await quadras.ListarAsync(ct);
        var ativos = await responsaveis.ListarAsync(somenteAtivos: true, ct);
        var listaDesignacoes = await designacoes.ListarAsync(ct);
        var regioes = await mapa.ListarAsync(ct);

        return new PainelDesignacoesResponse(
            listaTerritorios.Mapear(t => t.ParaResponse()),
            listaQuadras.Mapear(q => q.ParaResponse()),
            ativos.Mapear(r => r.ParaResponse()),
            listaDesignacoes.Mapear(d => d.ParaResponse()),
            regioes.Mapear(m => m.ParaResponse()));
    }

    public async Task<Resultado<DesignacaoCriadaResponse>> DesignarAsync(DesignarRequest request, CancellationToken ct)
    {
        await using var transacao = await unitOfWork.IniciarTransacaoAsync(ct);

        var territorio = await territorios.ObterPorIdAsync(request.TerritorioId, ct);
        if (territorio is null)
            return Erro.NaoEncontrado(CodigosErro.TerritorioNaoEncontrado, "Território não encontrado.");

        var responsavel = await responsaveis.ObterPorIdAsync(request.ResponsavelId, ct);
        if (responsavel is null)
            return Erro.NaoEncontrado(CodigosErro.ResponsavelNaoEncontrado, "Responsável não encontrado.");
        if (!responsavel.Ativo)
            return Erro.Conflito(CodigosErro.ResponsavelInativo, "Este responsável está inativo.");

        if (await designacoes.ExisteAbertaParaTerritorioAsync(territorio.Id, ct))
            return JaDesignado;

        var data = request.DataDesignacao ?? relogio.Hoje();
        var observacao = string.IsNullOrWhiteSpace(request.Observacao) ? null : request.Observacao.Trim();

        var designacao = new Designacao
        {
            Id = Guid.NewGuid(),
            TerritorioId = territorio.Id,
            ResponsavelId = responsavel.Id,
            TerritorioNome = territorio.Nome,
            ResponsavelNome = responsavel.Nome,
            ResponsavelCor = responsavel.Cor,
            DataDesignacao = data,
            Observacao = observacao,
        };

        // O índice único do banco é a garantia final contra duas designações simultâneas.
        if (!await designacoes.TentarInserirAsync(designacao, ct))
            return JaDesignado;

        var suasQuadras = await quadras.ListarPorTerritorioAsync(territorio.Id, ct);
        var lancados = await trabalhos.InserirIgnorandoRepetidosAsync(
            suasQuadras.Select(q => new Trabalho
            {
                Id = Guid.NewGuid(),
                TerritorioId = territorio.Id,
                QuadraId = q.Id,
                ResponsavelId = responsavel.Id,
                DesignacaoId = designacao.Id,
                TerritorioNome = territorio.Nome,
                QuadraNome = q.Nome,
                ResponsavelNome = responsavel.Nome,
                ResponsavelCor = responsavel.Cor,
                Data = data,
                Observacao = observacao,
            }).ToList(),
            ct);

        await transacao.ConfirmarAsync(ct);

        logger.LogInformation("Território {TerritorioId} designado para {ResponsavelId}", territorio.Id, responsavel.Id);
        return new DesignacaoCriadaResponse(designacao.Id, lancados);
    }

    public async Task<Resultado> DevolverAsync(Guid id, CancellationToken ct) =>
        await designacoes.DevolverAsync(id, relogio.Hoje(), ct)
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.DesignacaoNaoEncontrada, "Designação não encontrada ou já devolvida.");

    public async Task<QuantidadeResponse> DevolverTodasAsync(CancellationToken ct) =>
        new(await designacoes.DevolverTodasAsync(relogio.Hoje(), ct));

    public async Task<QuantidadeResponse> ExcluirAbertasAsync(CancellationToken ct)
    {
        var excluidas = await designacoes.ExcluirAbertasAsync(ct);
        logger.LogWarning("{Quantidade} designações abertas excluídas", excluidas);
        return new QuantidadeResponse(excluidas);
    }

    public async Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct) =>
        await designacoes.ExcluirAsync(id, ct)
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.DesignacaoNaoEncontrada, "Designação não encontrada.");

    public async Task<Resultado> SalvarMapaAsync(SalvarMapaRequest request, CancellationToken ct)
    {
        var existentes = (await territorios.ListarAsync(ct)).Select(t => t.Id).ToHashSet();
        if (request.Regioes.Any(r => !existentes.Contains(r.TerritorioId)))
            return Erro.Validacao(CodigosErro.TerritorioNaoEncontrado, "Há territórios no mapa que não existem mais.");

        var agora = relogio.AgoraUtc();
        await mapa.SalvarAsync(
            request.Regioes.Select(r => new TerritorioMapa
            {
                TerritorioId = r.TerritorioId, X = r.X, Y = r.Y, W = r.W, H = r.H, AtualizadoEm = agora,
            }).ToList(),
            ct);

        return Resultado.Ok();
    }
}

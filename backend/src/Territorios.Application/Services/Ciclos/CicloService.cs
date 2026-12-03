using Microsoft.Extensions.Logging;
using Territorios.Application.Abstractions;
using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Regras;
using Territorios.Shared.Errors;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Ciclos;

public interface ICicloService
{
    Task<IReadOnlyList<CicloResponse>> ListarAsync(CancellationToken ct);
    Task<IReadOnlyList<EstatisticaCasaResponse>> ListarEstatisticasCasasAsync(CancellationToken ct);
    Task<Resultado<IReadOnlyList<CasaDoCicloResponse>>> ListarNaoFaladasAsync(Guid cicloId, CancellationToken ct);

    /// <summary>
    /// Guarda a situação de todas as casas e zera as visitadas, tudo ou nada:
    /// se qualquer etapa falhar, nenhuma casa é zerada.
    /// </summary>
    Task<EncerramentoCicloResponse> EncerrarAsync(CancellationToken ct);
}

internal sealed class CicloService(
    ICicloRepository ciclos,
    IEnderecoRepository enderecos,
    IUnitOfWork unitOfWork,
    IRelogio relogio,
    IUsuarioAtual usuarioAtual,
    ILogger<CicloService> logger) : ICicloService
{
    private const int LimiteEstatisticas = 500;

    public async Task<IReadOnlyList<CicloResponse>> ListarAsync(CancellationToken ct) =>
        (await ciclos.ListarAsync(ct)).Mapear(c => c.ParaResponse());

    public async Task<IReadOnlyList<EstatisticaCasaResponse>> ListarEstatisticasCasasAsync(CancellationToken ct) =>
        (await ciclos.ListarEstatisticasCasasAsync(LimiteEstatisticas, ct)).Mapear(e => e.ParaResponse());

    public async Task<Resultado<IReadOnlyList<CasaDoCicloResponse>>> ListarNaoFaladasAsync(Guid cicloId, CancellationToken ct)
    {
        if (!await ciclos.ExisteAsync(cicloId, ct))
            return Erro.NaoEncontrado(CodigosErro.CicloNaoEncontrado, "Ciclo não encontrado.");

        return Resultado<IReadOnlyList<CasaDoCicloResponse>>.Ok(
            (await ciclos.ListarNaoFaladasAsync(cicloId, ct)).Mapear(h => h.ParaResponse()));
    }

    public async Task<EncerramentoCicloResponse> EncerrarAsync(CancellationToken ct)
    {
        await using var transacao = await unitOfWork.IniciarTransacaoAsync(ct);

        // As casas ficam travadas até o fim: ninguém marca uma casa entre a foto e o reset.
        var casas = await enderecos.ListarLocalizadosComTravaAsync(ct);
        var totais = RegrasCiclo.Totalizar(casas.Select(c => c.Endereco).ToList());

        var ciclo = new Ciclo
        {
            Id = Guid.NewGuid(),
            DataReset = relogio.AgoraUtc(),
            TotalCasas = totais.Casas,
            TotalFalados = totais.Falados,
            TotalCartas = totais.Cartas,
            TotalBloqueados = totais.Bloqueados,
            TotalNaoFalados = totais.NaoFalados,
        };

        await ciclos.InserirAsync(ciclo, ct);
        await ciclos.InserirHistoricoAsync(casas.Select(c => RegrasCiclo.FotografarCasa(ciclo.Id, c)).ToList(), ct);
        var zeradas = await enderecos.ZerarStatusAsync(RegrasCiclo.StatusZeradosNoEncerramento.ToList(), ct);

        await transacao.ConfirmarAsync(ct);

        logger.LogWarning("Ciclo {CicloId} encerrado por {UsuarioId}: {Casas} casas, {Zeradas} zeradas",
            ciclo.Id, usuarioAtual.Id, totais.Casas, zeradas);

        return new EncerramentoCicloResponse(ciclo.ParaResponse(), zeradas);
    }
}

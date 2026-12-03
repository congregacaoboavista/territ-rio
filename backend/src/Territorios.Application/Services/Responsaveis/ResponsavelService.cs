using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Responsaveis;

public interface IResponsavelService
{
    Task<Resultado<IdResponse>> CriarAsync(SalvarResponsavelRequest request, CancellationToken ct);
    Task<Resultado> AtualizarAsync(Guid id, SalvarResponsavelRequest request, CancellationToken ct);
    Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct);
}

internal sealed class ResponsavelService(IResponsavelRepository responsaveis) : IResponsavelService
{
    private static readonly Erro NaoEncontrado =
        Erro.NaoEncontrado(CodigosErro.ResponsavelNaoEncontrado, "Responsável não encontrado.");

    public async Task<Resultado<IdResponse>> CriarAsync(SalvarResponsavelRequest request, CancellationToken ct)
    {
        var responsavel = Montar(Guid.NewGuid(), request);
        await responsaveis.InserirAsync(responsavel, ct);
        return new IdResponse(responsavel.Id);
    }

    public async Task<Resultado> AtualizarAsync(Guid id, SalvarResponsavelRequest request, CancellationToken ct) =>
        await responsaveis.AtualizarAsync(Montar(id, request), ct) ? Resultado.Ok() : NaoEncontrado;

    public async Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct) =>
        await responsaveis.ExcluirAsync(id, ct) ? Resultado.Ok() : NaoEncontrado;

    // Responsável com dia da semana é um dirigente daquele dia; sem dia, é um grupo.
    private static Responsavel Montar(Guid id, SalvarResponsavelRequest request) => new()
    {
        Id = id,
        Nome = request.Nome.Trim(),
        DiaSemana = request.DiaSemana,
        Tipo = request.DiaSemana is null ? TipoResponsavel.Grupo : TipoResponsavel.Dia,
        Cor = request.Cor,
        Ativo = request.Ativo,
    };
}

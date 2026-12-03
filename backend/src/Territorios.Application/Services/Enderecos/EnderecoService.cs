using Territorios.Application.Abstractions;
using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.Extensions;
using Territorios.Core.Regras;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Enderecos;

public interface IEnderecoService
{
    /// <summary>Todas as casas com nomes de quadra e território (painel administrativo).</summary>
    Task<IReadOnlyList<EnderecoPainelResponse>> ListarPainelAsync(CancellationToken ct);

    /// <summary>Marca ou desmarca uma casa. Visitantes só marcam casas livres.</summary>
    Task<Resultado<EnderecoResponse>> AlterarStatusAsync(Guid id, AlterarStatusRequest request, CancellationToken ct);

    Task<Resultado> EditarAsync(Guid id, EditarEnderecoRequest request, CancellationToken ct);
    Task<Resultado> BloquearAsync(Guid id, CancellationToken ct);
    Task<Resultado> LiberarAsync(Guid id, CancellationToken ct);
    Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct);
    Task<Resultado<IReadOnlyList<EnderecoResponse>>> AdicionarCasasAsync(Guid quadraId, AdicionarCasasRequest request, CancellationToken ct);
    Task<Resultado> RenomearRuaAsync(Guid quadraId, RenomearRuaRequest request, CancellationToken ct);
    Task<Resultado> ExcluirRuaAsync(Guid quadraId, string rua, CancellationToken ct);
    Task<Resultado> ReordenarRuasAsync(Guid quadraId, OrdemRuasRequest request, CancellationToken ct);
    Task<Resultado> ReordenarCasasAsync(Guid quadraId, OrdemCasasRequest request, CancellationToken ct);
}

internal sealed class EnderecoService(
    IEnderecoRepository enderecos,
    IQuadraRepository quadras,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual,
    IRelogio relogio) : IEnderecoService
{
    private static readonly Erro NaoEncontrado =
        Erro.NaoEncontrado(CodigosErro.EnderecoNaoEncontrado, "Casa não encontrada.");

    private static readonly Erro QuadraNaoEncontrada =
        Erro.NaoEncontrado(CodigosErro.QuadraNaoEncontrada, "Quadra não encontrada.");

    public async Task<IReadOnlyList<EnderecoPainelResponse>> ListarPainelAsync(CancellationToken ct) =>
        (await enderecos.ListarLocalizadosAsync(ct)).Mapear(c => c.ParaPainel());

    public async Task<Resultado<EnderecoResponse>> AlterarStatusAsync(Guid id, AlterarStatusRequest request, CancellationToken ct)
    {
        if (!CodigosExtensions.TentarConverterStatus(request.Status, out var novoStatus))
            return Erro.Validacao(CodigosErro.DadosInvalidos, "Status inválido.");

        var endereco = await enderecos.ObterPorIdAsync(id, ct);
        if (endereco is null)
            return NaoEncontrado;

        switch (RegrasEndereco.AvaliarMudancaStatus(endereco, novoStatus, usuarioAtual.EhAdmin))
        {
            case AvaliacaoMudancaStatus.CasaBloqueada:
                return Erro.Conflito(CodigosErro.CasaBloqueada, "Este endereço está bloqueado (Não Visitar).");
            case AvaliacaoMudancaStatus.SomenteAdminAlteraCasaMarcada:
                return Erro.Proibido(CodigosErro.CasaJaMarcada,
                    "Esta casa já foi marcada. Se foi por engano, avise o responsável pelo território.");
            case AvaliacaoMudancaStatus.SemAlteracao:
                return endereco.ParaResponse();
        }

        endereco.Status = novoStatus;
        endereco.DataVisita = RegrasEndereco.DataDaVisita(novoStatus, relogio.Hoje());
        await enderecos.AtualizarStatusAsync(id, endereco.Status, endereco.DataVisita, ct);
        return endereco.ParaResponse();
    }

    public async Task<Resultado> EditarAsync(Guid id, EditarEnderecoRequest request, CancellationToken ct) =>
        await enderecos.AtualizarRuaENumeroAsync(id, request.Rua.Trim(), request.Numero.Trim(), ct)
            ? Resultado.Ok()
            : NaoEncontrado;

    public async Task<Resultado> BloquearAsync(Guid id, CancellationToken ct) =>
        await enderecos.BloquearAsync(id, ct) ? Resultado.Ok() : NaoEncontrado;

    public async Task<Resultado> LiberarAsync(Guid id, CancellationToken ct) =>
        await enderecos.LiberarAsync(id, ct) ? Resultado.Ok() : NaoEncontrado;

    public async Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct) =>
        await enderecos.ExcluirAsync(id, ct) ? Resultado.Ok() : NaoEncontrado;

    public async Task<Resultado<IReadOnlyList<EnderecoResponse>>> AdicionarCasasAsync(
        Guid quadraId, AdicionarCasasRequest request, CancellationToken ct)
    {
        var rua = request.Rua.Trim();
        var numeros = request.Numeros
            .Select(n => n?.Trim() ?? string.Empty)
            .Where(n => n.Length is > 0 and <= 30)
            .ToList();

        if (numeros.Count == 0)
            return Erro.Validacao(CodigosErro.DadosInvalidos, "Informe ao menos um número de casa.");

        await using var transacao = await unitOfWork.IniciarTransacaoAsync(ct);

        if (await quadras.ObterPorIdAsync(quadraId, ct) is null)
            return QuadraNaoEncontrada;

        // A ordem é calculada aqui, dentro da transação. Rua nova vai para o fim
        // da quadra; rua existente mantém a posição e o nome como está gravado.
        var existentes = await enderecos.ListarPorQuadraAsync(quadraId, ct);
        var daMesmaRua = existentes.Where(e => string.Equals(e.Rua, rua, StringComparison.OrdinalIgnoreCase)).ToList();

        var ordemRua = daMesmaRua.Count > 0
            ? daMesmaRua[0].OrdemRua
            : (existentes.Count > 0 ? existentes.Max(e => e.OrdemRua) : 0) + 1;
        var ruaGravada = daMesmaRua.Count > 0 ? daMesmaRua[0].Rua : rua;

        var novas = numeros.Select((numero, i) => new Endereco
        {
            Id = Guid.NewGuid(),
            QuadraId = quadraId,
            Rua = ruaGravada,
            Numero = numero,
            Status = StatusEndereco.Livre,
            OrdemRua = ordemRua,
            Ordem = RegrasEndereco.OrdemDaCasaNova(daMesmaRua, i),
        }).ToList();

        await enderecos.InserirLoteAsync(novas, ct);
        await transacao.ConfirmarAsync(ct);

        return Resultado<IReadOnlyList<EnderecoResponse>>.Ok(novas.Mapear(e => e.ParaResponse()));
    }

    public async Task<Resultado> RenomearRuaAsync(Guid quadraId, RenomearRuaRequest request, CancellationToken ct) =>
        await enderecos.RenomearRuaAsync(quadraId, request.RuaAtual, request.RuaNova.Trim(), ct) > 0
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.RuaNaoEncontrada, "Rua não encontrada nesta quadra.");

    public async Task<Resultado> ExcluirRuaAsync(Guid quadraId, string rua, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rua))
            return Erro.Validacao(CodigosErro.DadosInvalidos, "Informe a rua.");

        return await enderecos.ExcluirRuaAsync(quadraId, rua, ct) > 0
            ? Resultado.Ok()
            : Erro.NaoEncontrado(CodigosErro.RuaNaoEncontrada, "Rua não encontrada nesta quadra.");
    }

    public async Task<Resultado> ReordenarRuasAsync(Guid quadraId, OrdemRuasRequest request, CancellationToken ct)
    {
        if (request.Ruas.Distinct(StringComparer.Ordinal).Count() != request.Ruas.Count)
            return Erro.Validacao(CodigosErro.DadosInvalidos, "A lista de ruas tem nomes repetidos.");

        await enderecos.ReordenarRuasAsync(quadraId, request.Ruas, ct);
        return Resultado.Ok();
    }

    public async Task<Resultado> ReordenarCasasAsync(Guid quadraId, OrdemCasasRequest request, CancellationToken ct)
    {
        if (request.Ids.Distinct().Count() != request.Ids.Count)
            return Erro.Validacao(CodigosErro.DadosInvalidos, "A lista de casas tem itens repetidos.");

        await enderecos.ReordenarCasasAsync(quadraId, request.Ids, ct);
        return Resultado.Ok();
    }
}

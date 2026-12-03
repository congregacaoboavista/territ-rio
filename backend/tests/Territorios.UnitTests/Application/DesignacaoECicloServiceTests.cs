using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Territorios.Application.Services.Ciclos;
using Territorios.Application.Services.Designacoes;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.ValueObjects;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.UnitTests.Apoio;

namespace Territorios.UnitTests.Application;

public sealed class DesignacaoServiceTests
{
    private readonly IDesignacaoRepository _designacoes = Substitute.For<IDesignacaoRepository>();
    private readonly ITerritorioRepository _territorios = Substitute.For<ITerritorioRepository>();
    private readonly IQuadraRepository _quadras = Substitute.For<IQuadraRepository>();
    private readonly IResponsavelRepository _responsaveis = Substitute.For<IResponsavelRepository>();
    private readonly ITrabalhoRepository _trabalhos = Substitute.For<ITrabalhoRepository>();
    private readonly ITransacao _transacao;
    private readonly DesignacaoService _service;

    private readonly Territorio _territorio = new() { Id = Guid.NewGuid(), Nome = "Território 17" };
    private readonly Responsavel _responsavel = new() { Id = Guid.NewGuid(), Nome = "Grupo 1", Cor = "#1F4247", Ativo = true };

    public DesignacaoServiceTests()
    {
        var (unitOfWork, transacao) = Dubles.UnidadeDeTrabalho();
        _transacao = transacao;
        _territorios.ObterPorIdAsync(_territorio.Id, Arg.Any<CancellationToken>()).Returns(_territorio);
        _responsaveis.ObterPorIdAsync(_responsavel.Id, Arg.Any<CancellationToken>()).Returns(_responsavel);
        _service = new DesignacaoService(_designacoes, _territorios, _quadras, _responsaveis, _trabalhos,
            Substitute.For<ITerritorioMapaRepository>(), unitOfWork, Dubles.Relogio(), NullLogger<DesignacaoService>.Instance);
    }

    private DesignarRequest Pedido() => new(_territorio.Id, _responsavel.Id, null, null);

    [Fact]
    public async Task Territorio_ja_designado_responde_conflito_sem_gravar()
    {
        _designacoes.ExisteAbertaParaTerritorioAsync(_territorio.Id, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _service.DesignarAsync(Pedido(), CancellationToken.None);

        Assert.Equal(CodigosErro.TerritorioJaDesignado, resultado.Erro!.Codigo);
        await _designacoes.DidNotReceive().TentarInserirAsync(Arg.Any<Designacao>(), Arg.Any<CancellationToken>());
        await _transacao.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Corrida_perdida_no_indice_unico_tambem_e_conflito()
    {
        _designacoes.TentarInserirAsync(Arg.Any<Designacao>(), Arg.Any<CancellationToken>()).Returns(false);

        var resultado = await _service.DesignarAsync(Pedido(), CancellationToken.None);

        Assert.Equal(CodigosErro.TerritorioJaDesignado, resultado.Erro!.Codigo);
        await _transacao.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Responsavel_inativo_nao_recebe_territorio()
    {
        _responsavel.Ativo = false;

        var resultado = await _service.DesignarAsync(Pedido(), CancellationToken.None);

        Assert.Equal(CodigosErro.ResponsavelInativo, resultado.Erro!.Codigo);
    }

    [Fact]
    public async Task Designacao_grava_um_trabalho_por_quadra_na_mesma_transacao()
    {
        _designacoes.TentarInserirAsync(Arg.Any<Designacao>(), Arg.Any<CancellationToken>()).Returns(true);
        _quadras.ListarPorTerritorioAsync(_territorio.Id, Arg.Any<CancellationToken>()).Returns(
        [
            new Quadra { Id = Guid.NewGuid(), TerritorioId = _territorio.Id, Nome = "Quadra 01" },
            new Quadra { Id = Guid.NewGuid(), TerritorioId = _territorio.Id, Nome = "Quadra 02" },
        ]);
        _trabalhos.InserirIgnorandoRepetidosAsync(Arg.Any<IReadOnlyCollection<Trabalho>>(), Arg.Any<CancellationToken>()).Returns(2);

        var resultado = await _service.DesignarAsync(Pedido(), CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Equal(2, resultado.Valor!.QuadrasRegistradas);
        await _trabalhos.Received(1).InserirIgnorandoRepetidosAsync(
            Arg.Is<IReadOnlyCollection<Trabalho>>(t => t.Count == 2 && t.All(x => x.Data == Dubles.Hoje && x.ResponsavelId == _responsavel.Id)),
            Arg.Any<CancellationToken>());
        await _transacao.Received(1).ConfirmarAsync(Arg.Any<CancellationToken>());
    }
}

public sealed class CicloServiceTests
{
    [Fact]
    public async Task Encerrar_fotografa_zera_e_confirma_tudo_junto()
    {
        var ciclos = Substitute.For<ICicloRepository>();
        var enderecos = Substitute.For<IEnderecoRepository>();
        var (unitOfWork, transacao) = Dubles.UnidadeDeTrabalho();

        EnderecoLocalizado Casa(StatusEndereco status) =>
            new(new Endereco { Id = Guid.NewGuid(), Rua = "Rua A", Numero = "1", Status = status }, "Quadra 01", "Território 17");

        enderecos.ListarLocalizadosComTravaAsync(Arg.Any<CancellationToken>()).Returns(
            [Casa(StatusEndereco.Livre), Casa(StatusEndereco.Falado), Casa(StatusEndereco.Cartas), Casa(StatusEndereco.Bloqueado)]);
        enderecos.ZerarStatusAsync(Arg.Any<IReadOnlyCollection<StatusEndereco>>(), Arg.Any<CancellationToken>()).Returns(2);

        var service = new CicloService(ciclos, enderecos, unitOfWork, Dubles.Relogio(), Dubles.Admin(), NullLogger<CicloService>.Instance);
        var resultado = await service.EncerrarAsync(CancellationToken.None);

        Assert.Equal(2, resultado.CasasZeradas);
        Assert.Equal(4, resultado.Ciclo.TotalCasas);
        Assert.Equal(1, resultado.Ciclo.TotalFalados);
        Assert.Equal(1, resultado.Ciclo.TotalCartas);
        Assert.Equal(1, resultado.Ciclo.TotalBloqueados);
        Assert.Equal(1, resultado.Ciclo.TotalNaoFalados);

        await ciclos.Received(1).InserirHistoricoAsync(Arg.Is<IReadOnlyCollection<HistoricoCasa>>(h => h.Count == 4), Arg.Any<CancellationToken>());
        await enderecos.Received(1).ZerarStatusAsync(
            Arg.Is<IReadOnlyCollection<StatusEndereco>>(s => s.SequenceEqual(new[] { StatusEndereco.Falado, StatusEndereco.Cartas })),
            Arg.Any<CancellationToken>());
        await transacao.Received(1).ConfirmarAsync(Arg.Any<CancellationToken>());
    }
}

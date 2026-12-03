using NSubstitute;
using Territorios.Application.Abstractions;
using Territorios.Application.Services.Enderecos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.UnitTests.Apoio;

namespace Territorios.UnitTests.Application;

public sealed class EnderecoServiceTests
{
    private readonly IEnderecoRepository _enderecos = Substitute.For<IEnderecoRepository>();
    private readonly IQuadraRepository _quadras = Substitute.For<IQuadraRepository>();

    private EnderecoService Criar(IUsuarioAtual usuario) =>
        new(_enderecos, _quadras, Dubles.UnidadeDeTrabalho().UnitOfWork, usuario, Dubles.Relogio());

    private Endereco Casa(StatusEndereco status)
    {
        var casa = new Endereco { Id = Guid.NewGuid(), QuadraId = Guid.NewGuid(), Rua = "Rua A", Numero = "5", Status = status };
        _enderecos.ObterPorIdAsync(casa.Id, Arg.Any<CancellationToken>()).Returns(casa);
        return casa;
    }

    [Fact]
    public async Task Visitante_marca_casa_livre_com_a_data_de_hoje()
    {
        var casa = Casa(StatusEndereco.Livre);

        var resultado = await Criar(Dubles.Visitante()).AlterarStatusAsync(casa.Id, new AlterarStatusRequest("falado"), CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Equal("falado", resultado.Valor!.Status);
        Assert.Equal(Dubles.Hoje, resultado.Valor.DataVisita);
        await _enderecos.Received(1).AtualizarStatusAsync(casa.Id, StatusEndereco.Falado, Dubles.Hoje, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("livre")]
    [InlineData("cartas")]
    public async Task Visitante_e_assistente_nao_mexem_em_casa_ja_marcada(string novo)
    {
        foreach (var usuario in new[] { Dubles.Visitante(), Dubles.Assistente() })
        {
            var casa = Casa(StatusEndereco.Falado);

            var resultado = await Criar(usuario).AlterarStatusAsync(casa.Id, new AlterarStatusRequest(novo), CancellationToken.None);

            Assert.Equal(TipoErro.Proibido, resultado.Erro!.Tipo);
            Assert.Equal(CodigosErro.CasaJaMarcada, resultado.Erro.Codigo);
        }

        await _enderecos.DidNotReceiveWithAnyArgs().AtualizarStatusAsync(default, default, default, default);
    }

    [Fact]
    public async Task Admin_desmarca_e_a_data_some()
    {
        var casa = Casa(StatusEndereco.Cartas);

        var resultado = await Criar(Dubles.Admin()).AlterarStatusAsync(casa.Id, new AlterarStatusRequest("livre"), CancellationToken.None);

        Assert.True(resultado.Sucesso);
        await _enderecos.Received(1).AtualizarStatusAsync(casa.Id, StatusEndereco.Livre, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Casa_bloqueada_responde_conflito()
    {
        var casa = Casa(StatusEndereco.Bloqueado);

        var resultado = await Criar(Dubles.Admin()).AlterarStatusAsync(casa.Id, new AlterarStatusRequest("falado"), CancellationToken.None);

        Assert.Equal(CodigosErro.CasaBloqueada, resultado.Erro!.Codigo);
    }

    [Fact]
    public async Task Status_antigo_do_supabase_e_recusado()
    {
        var resultado = await Criar(Dubles.Admin()).AlterarStatusAsync(Guid.NewGuid(), new AlterarStatusRequest("false"), CancellationToken.None);

        Assert.Equal(TipoErro.Validacao, resultado.Erro!.Tipo);
    }

    [Fact]
    public async Task Casa_inexistente_responde_nao_encontrado()
    {
        var resultado = await Criar(Dubles.Admin()).AlterarStatusAsync(Guid.NewGuid(), new AlterarStatusRequest("falado"), CancellationToken.None);

        Assert.Equal(CodigosErro.EnderecoNaoEncontrado, resultado.Erro!.Codigo);
    }
}

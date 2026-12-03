using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Territorios.Application.Services.Acesso;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.UnitTests.Apoio;

namespace Territorios.UnitTests.Application;

public sealed class AuthServiceTests
{
    private readonly IUsuarioRepository _usuarios = Substitute.For<IUsuarioRepository>();
    private readonly ISenhaHasher _hasher = Substitute.For<ISenhaHasher>();
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITransacao _transacao;
    private readonly AuthService _service;

    private static readonly Usuario Rafael = new()
    {
        Id = Guid.NewGuid(), Nome = "Rafael", Login = "rafael", SenhaHash = "hash-guardado", Tipo = TipoUsuario.Admin,
    };

    public AuthServiceTests()
    {
        (_unitOfWork, _transacao) = Dubles.UnidadeDeTrabalho();
        _hasher.GerarHash(Arg.Any<string>()).Returns(chamada => $"hash({chamada.Arg<string>()})");
        _service = new AuthService(_usuarios, _hasher, _unitOfWork, NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task Entra_com_login_em_maiusculas_e_espacos()
    {
        _usuarios.ObterPorLoginAsync("rafael", Arg.Any<CancellationToken>()).Returns(Rafael);
        _hasher.Verificar("hash-guardado", "senha-certa").Returns(true);

        var resultado = await _service.EntrarAsync(new EntrarRequest("  Rafael ", "senha-certa"), CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Equal(Rafael.Id, resultado.Valor!.Id);
        Assert.Equal("admin", resultado.Valor.Tipo);
    }

    [Fact]
    public async Task Senha_errada_recusa_com_mensagem_generica()
    {
        _usuarios.ObterPorLoginAsync("rafael", Arg.Any<CancellationToken>()).Returns(Rafael);
        _hasher.Verificar("hash-guardado", "errada").Returns(false);

        var resultado = await _service.EntrarAsync(new EntrarRequest("rafael", "errada"), CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Equal(CodigosErro.LoginInvalido, resultado.Erro!.Codigo);
        Assert.Equal("Usuário ou senha incorretos.", resultado.Erro.Mensagem);
    }

    [Fact]
    public async Task Login_inexistente_tambem_confere_um_hash_para_nao_revelar_quem_existe()
    {
        var resultado = await _service.EntrarAsync(new EntrarRequest("ninguem", "qualquer"), CancellationToken.None);

        Assert.Equal(CodigosErro.LoginInvalido, resultado.Erro!.Codigo);
        Assert.Equal("Usuário ou senha incorretos.", resultado.Erro.Mensagem);
        _hasher.Received(1).Verificar(Arg.Any<string>(), "qualquer");
    }

    [Fact]
    public async Task Primeiro_admin_so_e_criado_com_o_banco_vazio()
    {
        _usuarios.ContarComTravaAsync(Arg.Any<CancellationToken>()).Returns(1);

        var resultado = await _service.CriarPrimeiroAdminAsync(
            new CriarPrimeiroAdminRequest("Ana", "ana", "senha-longa"), CancellationToken.None);

        Assert.Equal(CodigosErro.PrimeiroAcessoJaFeito, resultado.Erro!.Codigo);
        await _usuarios.DidNotReceive().InserirAsync(Arg.Any<Usuario>(), Arg.Any<CancellationToken>());
        await _transacao.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Primeiro_admin_guarda_hash_e_login_minusculo()
    {
        _usuarios.ContarComTravaAsync(Arg.Any<CancellationToken>()).Returns(0);

        var resultado = await _service.CriarPrimeiroAdminAsync(
            new CriarPrimeiroAdminRequest(" Ana ", " ANA ", "senha-longa"), CancellationToken.None);

        Assert.True(resultado.Sucesso);
        await _usuarios.Received(1).InserirAsync(
            Arg.Is<Usuario>(u => u.Login == "ana" && u.Nome == "Ana" && u.SenhaHash == "hash(senha-longa)" && u.Tipo == TipoUsuario.Admin),
            Arg.Any<CancellationToken>());
        await _transacao.Received(1).ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("admin", true)]
    [InlineData("assistente", false)]
    public async Task Sessao_cai_quando_o_papel_muda(string tipoNoCookie, bool continuaValida)
    {
        _usuarios.ObterPorIdAsync(Rafael.Id, Arg.Any<CancellationToken>()).Returns(Rafael);

        Assert.Equal(continuaValida, await _service.SessaoContinuaValidaAsync(Rafael.Id, tipoNoCookie, CancellationToken.None));
    }

    [Fact]
    public async Task Sessao_cai_quando_o_usuario_foi_excluido() =>
        Assert.False(await _service.SessaoContinuaValidaAsync(Guid.NewGuid(), "admin", CancellationToken.None));
}

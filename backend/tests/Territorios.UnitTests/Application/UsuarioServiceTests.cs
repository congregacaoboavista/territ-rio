using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Territorios.Application.Abstractions;
using Territorios.Application.Services.Usuarios;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.UnitTests.Apoio;

namespace Territorios.UnitTests.Application;

public sealed class UsuarioServiceTests
{
    private readonly IUsuarioRepository _usuarios = Substitute.For<IUsuarioRepository>();
    private readonly ISenhaHasher _hasher = Substitute.For<ISenhaHasher>();
    private readonly Guid _euId = Guid.NewGuid();

    private UsuarioService Criar(IUsuarioAtual? atual = null) =>
        new(_usuarios, _hasher, atual ?? Dubles.Admin(_euId), NullLogger<UsuarioService>.Instance);

    private Usuario Existente(TipoUsuario tipo)
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Nome = "Fulano", Login = "fulano", SenhaHash = "hash-antigo", Tipo = tipo };
        _usuarios.ObterPorIdAsync(usuario.Id, Arg.Any<CancellationToken>()).Returns(usuario);
        return usuario;
    }

    [Fact]
    public async Task Nao_exclui_o_proprio_usuario()
    {
        var resultado = await Criar().ExcluirAsync(_euId, CancellationToken.None);

        Assert.Equal(CodigosErro.ProprioUsuario, resultado.Erro!.Codigo);
        await _usuarios.DidNotReceive().ExcluirAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Nao_exclui_o_ultimo_admin()
    {
        var admin = Existente(TipoUsuario.Admin);
        _usuarios.ContarAdminsAsync(Arg.Any<CancellationToken>()).Returns(1);

        var resultado = await Criar().ExcluirAsync(admin.Id, CancellationToken.None);

        Assert.Equal(CodigosErro.UltimoAdmin, resultado.Erro!.Codigo);
        await _usuarios.DidNotReceive().ExcluirAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Nao_rebaixa_o_ultimo_admin()
    {
        var admin = Existente(TipoUsuario.Admin);
        _usuarios.ContarAdminsAsync(Arg.Any<CancellationToken>()).Returns(1);

        var resultado = await Criar().AtualizarAsync(
            admin.Id, new AtualizarUsuarioRequest("Fulano", "fulano", "assistente", null), CancellationToken.None);

        Assert.Equal(CodigosErro.UltimoAdmin, resultado.Erro!.Codigo);
        await _usuarios.DidNotReceive().AtualizarAsync(Arg.Any<Usuario>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Atualizar_sem_senha_mantem_o_hash()
    {
        var assistente = Existente(TipoUsuario.Assistente);

        var resultado = await Criar().AtualizarAsync(
            assistente.Id, new AtualizarUsuarioRequest("Novo Nome", "NOVO.Login", "assistente", null), CancellationToken.None);

        Assert.True(resultado.Sucesso);
        _hasher.DidNotReceive().GerarHash(Arg.Any<string>());
        await _usuarios.Received(1).AtualizarAsync(
            Arg.Is<Usuario>(u => u.SenhaHash == "hash-antigo" && u.Login == "novo.login" && u.Nome == "Novo Nome"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Atualizar_com_senha_gera_novo_hash()
    {
        var assistente = Existente(TipoUsuario.Assistente);
        _hasher.GerarHash("senha-nova-123").Returns("hash-novo");

        await Criar().AtualizarAsync(
            assistente.Id, new AtualizarUsuarioRequest("Fulano", "fulano", "assistente", "senha-nova-123"), CancellationToken.None);

        await _usuarios.Received(1).AtualizarAsync(Arg.Is<Usuario>(u => u.SenhaHash == "hash-novo"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_repetido_ignorando_maiusculas_e_recusado()
    {
        _usuarios.LoginEmUsoAsync("ana", null, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await Criar().CriarAsync(new CriarUsuarioRequest("Ana", "ANA", "senha-longa", "assistente"), CancellationToken.None);

        Assert.Equal(CodigosErro.LoginEmUso, resultado.Erro!.Codigo);
        await _usuarios.DidNotReceive().InserirAsync(Arg.Any<Usuario>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Novo_usuario_e_gravado_so_com_hash()
    {
        _hasher.GerarHash("senha-longa").Returns("hash-gerado");

        var resultado = await Criar().CriarAsync(new CriarUsuarioRequest("Ana", "Ana", "senha-longa", "assistente"), CancellationToken.None);

        Assert.True(resultado.Sucesso);
        await _usuarios.Received(1).InserirAsync(
            Arg.Is<Usuario>(u => u.SenhaHash == "hash-gerado" && u.Login == "ana" && u.Tipo == TipoUsuario.Assistente),
            Arg.Any<CancellationToken>());
    }
}

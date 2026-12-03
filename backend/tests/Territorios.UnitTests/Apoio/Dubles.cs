using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Territorios.Application.Abstractions;
using Territorios.Core.Contracts;

namespace Territorios.UnitTests.Apoio;

/// <summary>Objetos de apoio comuns aos testes dos services.</summary>
internal static class Dubles
{
    public static readonly DateOnly Hoje = new(2026, 12, 2);

    public static IRelogio Relogio()
    {
        var relogio = Substitute.For<IRelogio>();
        relogio.Hoje().Returns(Hoje);
        relogio.AgoraUtc().Returns(new DateTime(2026, 12, 2, 15, 0, 0, DateTimeKind.Utc));
        return relogio;
    }

    public static IUsuarioAtual Visitante() => Usuario(id: null, autenticado: false, ehAdmin: false);

    public static IUsuarioAtual Assistente(Guid? id = null) => Usuario(id ?? Guid.NewGuid(), autenticado: true, ehAdmin: false);

    public static IUsuarioAtual Admin(Guid? id = null) => Usuario(id ?? Guid.NewGuid(), autenticado: true, ehAdmin: true);

    /// <summary>Unidade de trabalho falsa que devolve uma transação observável.</summary>
    public static (IUnitOfWork UnitOfWork, ITransacao Transacao) UnidadeDeTrabalho()
    {
        var transacao = Substitute.For<ITransacao>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.IniciarTransacaoAsync(Arg.Any<CancellationToken>()).Returns(transacao);
        return (unitOfWork, transacao);
    }

    public static FakeTimeProvider TempoEm(DateTimeOffset instante) => new(instante);

    private static IUsuarioAtual Usuario(Guid? id, bool autenticado, bool ehAdmin)
    {
        var usuario = Substitute.For<IUsuarioAtual>();
        usuario.Id.Returns(id);
        usuario.Autenticado.Returns(autenticado);
        usuario.EhAdmin.Returns(ehAdmin);
        return usuario;
    }
}

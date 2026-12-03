namespace Territorios.Core.Contracts;

/// <summary>
/// Controla transações. Todos os repositórios usados dentro de uma transação
/// participam dela. Se a transação for descartada sem <see cref="ITransacao.ConfirmarAsync"/>,
/// tudo é desfeito.
/// </summary>
public interface IUnitOfWork
{
    Task<ITransacao> IniciarTransacaoAsync(CancellationToken ct);
}

public interface ITransacao : IAsyncDisposable
{
    Task ConfirmarAsync(CancellationToken ct);
}

/// <summary>Gera e confere hash de senha. A senha em texto nunca é guardada.</summary>
public interface ISenhaHasher
{
    string GerarHash(string senha);
    bool Verificar(string hash, string senhaInformada);
}

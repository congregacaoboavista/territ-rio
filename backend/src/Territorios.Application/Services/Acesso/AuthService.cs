using Microsoft.Extensions.Logging;
using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.Extensions;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Acesso;

public interface IAuthService
{
    Task<SituacaoAcessoResponse> ObterSituacaoAsync(CancellationToken ct);
    Task<Resultado<UsuarioSessaoResponse>> EntrarAsync(EntrarRequest request, CancellationToken ct);
    Task<Resultado<UsuarioSessaoResponse>> CriarPrimeiroAdminAsync(CriarPrimeiroAdminRequest request, CancellationToken ct);

    /// <summary>Confere se o usuário do cookie ainda existe e continua com o mesmo papel.</summary>
    Task<bool> SessaoContinuaValidaAsync(Guid usuarioId, string tipo, CancellationToken ct);
}

internal sealed class AuthService(
    IUsuarioRepository usuarios,
    ISenhaHasher hasher,
    IUnitOfWork unitOfWork,
    ILogger<AuthService> logger) : IAuthService
{
    // Hash de uma senha qualquer: conferido quando o login não existe, para a
    // resposta levar o mesmo tempo e não revelar quais logins são válidos.
    private static string? _hashFicticio;

    public async Task<SituacaoAcessoResponse> ObterSituacaoAsync(CancellationToken ct) =>
        new(await usuarios.ContarAsync(ct) == 0);

    public async Task<Resultado<UsuarioSessaoResponse>> EntrarAsync(EntrarRequest request, CancellationToken ct)
    {
        var usuario = await usuarios.ObterPorLoginAsync(Usuario.NormalizarLogin(request.Login), ct);

        if (usuario is null)
        {
            hasher.Verificar(_hashFicticio ??= hasher.GerarHash(Guid.NewGuid().ToString()), request.Senha);
            logger.LogWarning("Login recusado: usuário inexistente");
            return Erro.NaoAutorizado(CodigosErro.LoginInvalido, "Usuário ou senha incorretos.");
        }

        if (!hasher.Verificar(usuario.SenhaHash, request.Senha))
        {
            logger.LogWarning("Login recusado: senha incorreta para o usuário {UsuarioId}", usuario.Id);
            return Erro.NaoAutorizado(CodigosErro.LoginInvalido, "Usuário ou senha incorretos.");
        }

        logger.LogInformation("Login do usuário {UsuarioId}", usuario.Id);
        return usuario.ParaSessao();
    }

    public async Task<Resultado<UsuarioSessaoResponse>> CriarPrimeiroAdminAsync(CriarPrimeiroAdminRequest request, CancellationToken ct)
    {
        await using var transacao = await unitOfWork.IniciarTransacaoAsync(ct);

        // A tabela fica travada até o fim da transação: duas pessoas abrindo o
        // "Primeiro acesso" ao mesmo tempo não conseguem criar dois administradores.
        if (await usuarios.ContarComTravaAsync(ct) > 0)
            return Erro.Conflito(CodigosErro.PrimeiroAcessoJaFeito, "O administrador já foi criado. Faça login.");

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome.Trim(),
            Login = Usuario.NormalizarLogin(request.Login),
            SenhaHash = hasher.GerarHash(request.Senha),
            Tipo = TipoUsuario.Admin,
        };

        await usuarios.InserirAsync(usuario, ct);
        await transacao.ConfirmarAsync(ct);

        logger.LogInformation("Primeiro administrador criado: {UsuarioId}", usuario.Id);
        return usuario.ParaSessao();
    }

    public async Task<bool> SessaoContinuaValidaAsync(Guid usuarioId, string tipo, CancellationToken ct)
    {
        var usuario = await usuarios.ObterPorIdAsync(usuarioId, ct);
        return usuario is not null && usuario.Tipo.ParaCodigo() == tipo;
    }
}

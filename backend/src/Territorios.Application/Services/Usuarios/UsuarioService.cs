using Microsoft.Extensions.Logging;
using Territorios.Application.Abstractions;
using Territorios.Application.Mapeamentos;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.Extensions;
using Territorios.Shared.Errors;
using Territorios.Shared.Requests;
using Territorios.Shared.Responses;

namespace Territorios.Application.Services.Usuarios;

public interface IUsuarioService
{
    Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct);
    Task<Resultado<IdResponse>> CriarAsync(CriarUsuarioRequest request, CancellationToken ct);
    Task<Resultado> AtualizarAsync(Guid id, AtualizarUsuarioRequest request, CancellationToken ct);
    Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct);
}

internal sealed class UsuarioService(
    IUsuarioRepository usuarios,
    ISenhaHasher hasher,
    IUsuarioAtual usuarioAtual,
    ILogger<UsuarioService> logger) : IUsuarioService
{
    public async Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct) =>
        (await usuarios.ListarAsync(ct)).Mapear(u => u.ParaResponse());

    public async Task<Resultado<IdResponse>> CriarAsync(CriarUsuarioRequest request, CancellationToken ct)
    {
        if (!CodigosExtensions.TentarConverterTipoUsuario(request.Tipo, out var tipo))
            return Erro.Validacao(CodigosErro.DadosInvalidos, "Tipo de usuário inválido.");

        var login = Usuario.NormalizarLogin(request.Login);
        if (await usuarios.LoginEmUsoAsync(login, null, ct))
            return Erro.Conflito(CodigosErro.LoginEmUso, "Já existe um usuário com esse login.");

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome.Trim(),
            Login = login,
            SenhaHash = hasher.GerarHash(request.Senha),
            Tipo = tipo,
        };

        await usuarios.InserirAsync(usuario, ct);
        logger.LogInformation("Usuário {UsuarioId} criado por {AutorId}", usuario.Id, usuarioAtual.Id);
        return new IdResponse(usuario.Id);
    }

    public async Task<Resultado> AtualizarAsync(Guid id, AtualizarUsuarioRequest request, CancellationToken ct)
    {
        if (!CodigosExtensions.TentarConverterTipoUsuario(request.Tipo, out var tipo))
            return Erro.Validacao(CodigosErro.DadosInvalidos, "Tipo de usuário inválido.");

        var usuario = await usuarios.ObterPorIdAsync(id, ct);
        if (usuario is null)
            return Erro.NaoEncontrado(CodigosErro.UsuarioNaoEncontrado, "Usuário não encontrado.");

        var login = Usuario.NormalizarLogin(request.Login);
        if (await usuarios.LoginEmUsoAsync(login, id, ct))
            return Erro.Conflito(CodigosErro.LoginEmUso, "Já existe um usuário com esse login.");

        if (usuario.EhAdmin && tipo != TipoUsuario.Admin && await usuarios.ContarAdminsAsync(ct) <= 1)
            return Erro.Conflito(CodigosErro.UltimoAdmin, "O sistema precisa ter pelo menos um administrador.");

        usuario.Nome = request.Nome.Trim();
        usuario.Login = login;
        usuario.Tipo = tipo;
        if (!string.IsNullOrEmpty(request.Senha))
            usuario.SenhaHash = hasher.GerarHash(request.Senha);

        await usuarios.AtualizarAsync(usuario, ct);
        logger.LogInformation("Usuário {UsuarioId} alterado por {AutorId}", id, usuarioAtual.Id);
        return Resultado.Ok();
    }

    public async Task<Resultado> ExcluirAsync(Guid id, CancellationToken ct)
    {
        if (id == usuarioAtual.Id)
            return Erro.Conflito(CodigosErro.ProprioUsuario, "Você não pode excluir o próprio usuário.");

        var usuario = await usuarios.ObterPorIdAsync(id, ct);
        if (usuario is null)
            return Erro.NaoEncontrado(CodigosErro.UsuarioNaoEncontrado, "Usuário não encontrado.");

        if (usuario.EhAdmin && await usuarios.ContarAdminsAsync(ct) <= 1)
            return Erro.Conflito(CodigosErro.UltimoAdmin, "O sistema precisa ter pelo menos um administrador.");

        await usuarios.ExcluirAsync(id, ct);
        logger.LogInformation("Usuário {UsuarioId} excluído por {AutorId}", id, usuarioAtual.Id);
        return Resultado.Ok();
    }
}

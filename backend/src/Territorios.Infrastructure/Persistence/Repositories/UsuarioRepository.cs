using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Extensions;

namespace Territorios.Infrastructure.Persistence.Repositories;

internal sealed class UsuarioRepository(ConexaoBanco banco) : RepositorioBase(banco), IUsuarioRepository
{
    private const string Colunas = "id, nome, login, senha_hash, tipo, created_at";

    public Task<int> ContarAsync(CancellationToken ct) =>
        EscalarAsync<int>("select count(*)::int from usuarios", null, ct);

    public async Task<int> ContarComTravaAsync(CancellationToken ct)
    {
        ExigirTransacao();
        await ExecutarAsync("lock table usuarios in exclusive mode", null, ct);
        return await ContarAsync(ct);
    }

    public Task<int> ContarAdminsAsync(CancellationToken ct) =>
        EscalarAsync<int>("select count(*)::int from usuarios where tipo = 'admin'", null, ct);

    public Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        ObterUmAsync<Usuario>($"select {Colunas} from usuarios where id = @id", new { id }, ct);

    public Task<Usuario?> ObterPorLoginAsync(string login, CancellationToken ct) =>
        ObterUmAsync<Usuario>($"select {Colunas} from usuarios where login = @login", new { login }, ct);

    public Task<bool> LoginEmUsoAsync(string login, Guid? exceto, CancellationToken ct) =>
        EscalarAsync<bool>(
            "select exists(select 1 from usuarios where login = @login and (@exceto::uuid is null or id <> @exceto))",
            new { login, exceto }, ct);

    public Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<Usuario>($"select {Colunas} from usuarios order by nome", null, ct);

    public async Task InserirAsync(Usuario usuario, CancellationToken ct)
    {
        usuario.CreatedAt = await EscalarAsync<DateTime>(
            """
            insert into usuarios (id, nome, login, senha_hash, tipo)
            values (@Id, @Nome, @Login, @SenhaHash, @Tipo)
            returning created_at
            """,
            new { usuario.Id, usuario.Nome, usuario.Login, usuario.SenhaHash, Tipo = usuario.Tipo.ParaCodigo() }, ct);
    }

    public async Task<bool> AtualizarAsync(Usuario usuario, CancellationToken ct) =>
        await ExecutarAsync(
            "update usuarios set nome = @Nome, login = @Login, senha_hash = @SenhaHash, tipo = @Tipo where id = @Id",
            new { usuario.Id, usuario.Nome, usuario.Login, usuario.SenhaHash, Tipo = usuario.Tipo.ParaCodigo() }, ct) > 0;

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync("delete from usuarios where id = @id", new { id }, ct) > 0;
}

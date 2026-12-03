using Territorios.Core.Contracts;
using Territorios.Core.Entities;

namespace Territorios.Infrastructure.Persistence.Repositories;

internal sealed class TerritorioRepository(ConexaoBanco banco) : RepositorioBase(banco), ITerritorioRepository
{
    public Task<IReadOnlyList<Territorio>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<Territorio>("select id, nome, bairro from territorios order by nome", null, ct);

    public Task<Territorio?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        ObterUmAsync<Territorio>("select id, nome, bairro from territorios where id = @id", new { id }, ct);

    public Task InserirAsync(Territorio territorio, CancellationToken ct) =>
        ExecutarAsync("insert into territorios (id, nome, bairro) values (@Id, @Nome, @Bairro)", territorio, ct);

    public async Task<bool> AtualizarAsync(Territorio territorio, CancellationToken ct) =>
        await ExecutarAsync("update territorios set nome = @Nome, bairro = @Bairro where id = @Id", territorio, ct) > 0;

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync("delete from territorios where id = @id", new { id }, ct) > 0;
}

internal sealed class QuadraRepository(ConexaoBanco banco) : RepositorioBase(banco), IQuadraRepository
{
    public Task<IReadOnlyList<Quadra>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<Quadra>("select id, territorio_id, nome from quadras order by nome", null, ct);

    public Task<IReadOnlyList<Quadra>> ListarPorTerritorioAsync(Guid territorioId, CancellationToken ct) =>
        ConsultarAsync<Quadra>(
            "select id, territorio_id, nome from quadras where territorio_id = @territorioId order by nome",
            new { territorioId }, ct);

    public Task<Quadra?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        ObterUmAsync<Quadra>("select id, territorio_id, nome from quadras where id = @id", new { id }, ct);

    public Task InserirAsync(Quadra quadra, CancellationToken ct) =>
        ExecutarAsync("insert into quadras (id, territorio_id, nome) values (@Id, @TerritorioId, @Nome)", quadra, ct);

    public async Task<bool> RenomearAsync(Guid id, string nome, CancellationToken ct) =>
        await ExecutarAsync("update quadras set nome = @nome where id = @id", new { id, nome }, ct) > 0;

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync("delete from quadras where id = @id", new { id }, ct) > 0;
}

internal sealed class TerritorioMapaRepository(ConexaoBanco banco) : RepositorioBase(banco), ITerritorioMapaRepository
{
    public Task<IReadOnlyList<TerritorioMapa>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<TerritorioMapa>("select territorio_id, x, y, w, h, atualizado_em from territorio_mapa", null, ct);

    public Task SalvarAsync(IReadOnlyCollection<TerritorioMapa> regioes, CancellationToken ct) =>
        ExecutarAsync(
            """
            insert into territorio_mapa (territorio_id, x, y, w, h, atualizado_em)
            values (@TerritorioId, @X, @Y, @W, @H, @AtualizadoEm)
            on conflict (territorio_id) do update
               set x = excluded.x, y = excluded.y, w = excluded.w, h = excluded.h,
                   atualizado_em = excluded.atualizado_em
            """,
            regioes, ct);
}

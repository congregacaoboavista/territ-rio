using Dapper;
using Territorios.Core.Contracts;
using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.Extensions;
using Territorios.Core.ValueObjects;

namespace Territorios.Infrastructure.Persistence.Repositories;

internal sealed class EnderecoRepository(ConexaoBanco banco) : RepositorioBase(banco), IEnderecoRepository
{
    private const string Colunas = "e.id, e.quadra_id, e.rua, e.numero, e.status, e.data_visita, e.is_bloqueado, e.ordem_rua, e.ordem";
    private const string Ordem = "e.ordem_rua, e.ordem, e.numero";

    private const string SelectLocalizado = $"""
        select {Colunas}, q.nome as quadra_nome, t.nome as territorio_nome
          from enderecos e
          left join quadras q on q.id = e.quadra_id
          left join territorios t on t.id = q.territorio_id
         order by t.nome, q.nome, {Ordem}
        """;

    public Task<IReadOnlyList<Endereco>> ListarAsync(CancellationToken ct) =>
        ConsultarAsync<Endereco>($"select {Colunas} from enderecos e order by e.quadra_id, {Ordem}", null, ct);

    public Task<IReadOnlyList<Endereco>> ListarPorQuadraAsync(Guid quadraId, CancellationToken ct) =>
        ConsultarAsync<Endereco>(
            $"select {Colunas} from enderecos e where e.quadra_id = @quadraId order by {Ordem}", new { quadraId }, ct);

    public Task<IReadOnlyList<Endereco>> ListarPorTerritorioAsync(Guid territorioId, CancellationToken ct) =>
        ConsultarAsync<Endereco>(
            $"""
            select {Colunas}
              from enderecos e
              join quadras q on q.id = e.quadra_id
             where q.territorio_id = @territorioId
             order by e.quadra_id, {Ordem}
            """,
            new { territorioId }, ct);

    public Task<IReadOnlyList<EnderecoLocalizado>> ListarLocalizadosAsync(CancellationToken ct) =>
        ConsultarLocalizadosAsync(SelectLocalizado, ct);

    public Task<IReadOnlyList<EnderecoLocalizado>> ListarLocalizadosComTravaAsync(CancellationToken ct)
    {
        ExigirTransacao();
        return ConsultarLocalizadosAsync(SelectLocalizado + "\n for update of e", ct);
    }

    public Task<Endereco?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        ObterUmAsync<Endereco>($"select {Colunas} from enderecos e where e.id = @id", new { id }, ct);

    public async Task<bool> AtualizarStatusAsync(Guid id, StatusEndereco status, DateOnly? dataVisita, CancellationToken ct) =>
        await ExecutarAsync(
            "update enderecos set status = @status, data_visita = @dataVisita where id = @id",
            new { id, status = status.ParaCodigo(), dataVisita }, ct) > 0;

    public async Task<bool> AtualizarRuaENumeroAsync(Guid id, string rua, string numero, CancellationToken ct) =>
        await ExecutarAsync(
            "update enderecos set rua = @rua, numero = @numero where id = @id", new { id, rua, numero }, ct) > 0;

    public async Task<bool> BloquearAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync(
            "update enderecos set status = 'bloqueado', data_visita = null where id = @id", new { id }, ct) > 0;

    public async Task<bool> LiberarAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync(
            "update enderecos set status = 'livre', is_bloqueado = false, data_visita = null where id = @id",
            new { id }, ct) > 0;

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct) =>
        await ExecutarAsync("delete from enderecos where id = @id", new { id }, ct) > 0;

    public Task InserirLoteAsync(IReadOnlyCollection<Endereco> enderecos, CancellationToken ct) =>
        ExecutarAsync(
            """
            insert into enderecos (id, quadra_id, rua, numero, status, data_visita, is_bloqueado, ordem_rua, ordem)
            values (@Id, @QuadraId, @Rua, @Numero, @Status, @DataVisita, @IsBloqueado, @OrdemRua, @Ordem)
            """,
            enderecos.Select(e => new
            {
                e.Id, e.QuadraId, e.Rua, e.Numero, Status = e.Status.ParaCodigo(), e.DataVisita, e.IsBloqueado, e.OrdemRua, e.Ordem,
            }).ToList(),
            ct);

    public Task<int> RenomearRuaAsync(Guid quadraId, string ruaAtual, string ruaNova, CancellationToken ct) =>
        ExecutarAsync(
            "update enderecos set rua = @ruaNova where quadra_id = @quadraId and rua = @ruaAtual",
            new { quadraId, ruaAtual, ruaNova }, ct);

    public Task<int> ExcluirRuaAsync(Guid quadraId, string rua, CancellationToken ct) =>
        ExecutarAsync("delete from enderecos where quadra_id = @quadraId and rua = @rua", new { quadraId, rua }, ct);

    public Task<int> ReordenarRuasAsync(Guid quadraId, IReadOnlyList<string> ruasNaOrdem, CancellationToken ct) =>
        ExecutarAsync(
            """
            update enderecos e
               set ordem_rua = o.posicao
              from unnest(@ruas::text[]) with ordinality as o(rua, posicao)
             where e.quadra_id = @quadraId and e.rua = o.rua
            """,
            new { quadraId, ruas = ruasNaOrdem.ToArray() }, ct);

    public Task<int> ReordenarCasasAsync(Guid quadraId, IReadOnlyList<Guid> idsNaOrdem, CancellationToken ct) =>
        ExecutarAsync(
            """
            update enderecos e
               set ordem = o.posicao::int
              from unnest(@ids::uuid[]) with ordinality as o(id, posicao)
             where e.quadra_id = @quadraId and e.id = o.id
            """,
            new { quadraId, ids = idsNaOrdem.ToArray() }, ct);

    public Task<int> ZerarStatusAsync(IReadOnlyCollection<StatusEndereco> statusParaZerar, CancellationToken ct) =>
        ExecutarAsync(
            "update enderecos set status = 'livre', data_visita = null where status = any(@status::text[])",
            new { status = statusParaZerar.Select(s => s.ParaCodigo()).ToArray() }, ct);

    private async Task<IReadOnlyList<EnderecoLocalizado>> ConsultarLocalizadosAsync(string sql, CancellationToken ct)
    {
        var conexao = await ConexaoAsync(ct);
        var linhas = await conexao.QueryAsync<Endereco, NomesLocalizacao, EnderecoLocalizado>(
            Comando(sql, null, ct),
            (endereco, nomes) => new EnderecoLocalizado(endereco, nomes?.QuadraNome, nomes?.TerritorioNome),
            splitOn: "quadra_nome");
        return linhas.AsList();
    }

    private sealed class NomesLocalizacao
    {
        public string? QuadraNome { get; set; }
        public string? TerritorioNome { get; set; }
    }
}

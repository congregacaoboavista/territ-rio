using Territorios.Core.Entities;
using Territorios.Core.Extensions;
using Territorios.Core.ValueObjects;
using Territorios.Shared.Responses;

namespace Territorios.Application.Mapeamentos;

/// <summary>Conversão das entidades do Core para os modelos de resposta da API.</summary>
internal static class Mapeamentos
{
    public static UsuarioSessaoResponse ParaSessao(this Usuario u) => new(u.Id, u.Nome, u.Login, u.Tipo.ParaCodigo());

    public static UsuarioResponse ParaResponse(this Usuario u) => new(u.Id, u.Nome, u.Login, u.Tipo.ParaCodigo(), u.CreatedAt);

    public static TerritorioResponse ParaResponse(this Territorio t) => new(t.Id, t.Nome, t.Bairro);

    public static QuadraResponse ParaResponse(this Quadra q) => new(q.Id, q.Nome, q.TerritorioId);

    public static EnderecoResponse ParaResponse(this Endereco e) =>
        new(e.Id, e.QuadraId, e.Rua, e.Numero, e.Status.ParaCodigo(), e.DataVisita, e.IsBloqueado, e.OrdemRua, e.Ordem);

    public static SituacaoCasaResponse ParaSituacao(this Endereco e) => new(e.Status.ParaCodigo(), e.IsBloqueado);

    public static ProgressoCasaResponse ParaProgresso(this Endereco e) => new(e.QuadraId, e.Status.ParaCodigo(), e.IsBloqueado);

    public static EnderecoPainelResponse ParaPainel(this EnderecoLocalizado c)
    {
        var e = c.Endereco;
        return new EnderecoPainelResponse(
            e.Id, e.QuadraId, e.Rua, e.Numero, e.Status.ParaCodigo(), e.DataVisita, e.IsBloqueado, e.OrdemRua, e.Ordem,
            new LocalizacaoQuadraResponse(c.QuadraNome, new NomeResponse(c.TerritorioNome)));
    }

    public static ResponsavelResponse ParaResponse(this Responsavel r) =>
        new(r.Id, r.Nome, r.Tipo.ParaCodigo(), r.Cor, r.Ordem, r.Ativo, r.DiaSemana, r.CreatedAt);

    public static DesignacaoResponse ParaResponse(this Designacao d) =>
        new(d.Id, d.TerritorioId, d.ResponsavelId, d.TerritorioNome, d.ResponsavelNome, d.ResponsavelCor,
            d.DataDesignacao, d.DataDevolucao, d.Observacao, d.CreatedAt);

    public static RegiaoMapaResponse ParaResponse(this TerritorioMapa m) => new(m.TerritorioId, m.X, m.Y, m.W, m.H);

    public static TrabalhoResponse ParaResponse(this Trabalho t) =>
        new(t.Id, t.TerritorioId, t.QuadraId, t.ResponsavelId, t.DesignacaoId, t.TerritorioNome, t.QuadraNome,
            t.ResponsavelNome, t.ResponsavelCor, t.Data, t.Observacao);

    public static CicloResponse ParaResponse(this Ciclo c) =>
        new(c.Id, c.Nome, c.DataInicio, c.DataReset, c.TotalCasas, c.TotalFalados, c.TotalCartas,
            c.TotalNaoFalados, c.TotalBloqueados, c.Observacao);

    public static EstatisticaCasaResponse ParaResponse(this EstatisticaCasa e) =>
        new(e.EnderecoId, e.TerritorioNome, e.QuadraNome, e.Rua, e.Numero, e.CiclosRegistrados, e.CiclosFalados,
            e.CiclosSemFalar, e.PctSemFalar, e.UltimaVezFalado);

    public static CasaDoCicloResponse ParaResponse(this HistoricoCasa h) =>
        new(h.TerritorioNome, h.QuadraNome, h.Rua, h.Numero, h.Status, h.Falado);

    public static IReadOnlyList<TDestino> Mapear<TOrigem, TDestino>(this IEnumerable<TOrigem> itens, Func<TOrigem, TDestino> mapear) =>
        itens.Select(mapear).ToList();
}

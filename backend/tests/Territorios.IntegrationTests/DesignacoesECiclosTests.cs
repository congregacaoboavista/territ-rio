using System.Net;
using Territorios.IntegrationTests.Infra;
using Territorios.Shared.Responses;

namespace Territorios.IntegrationTests;

[Collection(ColecaoApi.Nome)]
public sealed class DesignacoesECiclosTests(ApiFactory api)
{
    [Fact]
    public async Task Territorio_ja_designado_responde_409()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var cenario = await Cenario.MontarAsync(admin);
        var assistente = await api.EntrarComoAsync(Papel.Assistente);
        var responsavel = await (await assistente.PostAsJsonAsync("/api/responsaveis",
            new { nome = "Grupo Centro", cor = "#1F4247", dia_semana = (int?)null, ativo = true })).LerAsync<IdResponse>();

        var primeira = await assistente.PostAsJsonAsync("/api/designacoes",
            new { territorio_id = cenario.TerritorioId, responsavel_id = responsavel.Id });
        Assert.Equal(HttpStatusCode.Created, primeira.StatusCode);
        var criada = await primeira.LerAsync<DesignacaoCriadaResponse>();
        Assert.Equal(1, criada.QuadrasRegistradas);

        var segunda = await assistente.PostAsJsonAsync("/api/designacoes",
            new { territorio_id = cenario.TerritorioId, responsavel_id = responsavel.Id });
        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
        Assert.Equal("TERRITORIO_JA_DESIGNADO", await segunda.CodigoErroAsync());

        // Devolvido, pode ser designado de novo.
        (await assistente.PostAsync($"/api/designacoes/{criada.Id}/devolver", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, (await assistente.PostAsJsonAsync("/api/designacoes",
            new { territorio_id = cenario.TerritorioId, responsavel_id = responsavel.Id })).StatusCode);
    }

    [Fact]
    public async Task Encerrar_ciclo_guarda_a_foto_e_zera_so_as_visitadas()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var cenario = await Cenario.MontarAsync(admin, "Rua do Ciclo", "1", "2", "3", "4");
        var visitante = api.CriarCliente();
        (await visitante.PutAsJsonAsync($"/api/enderecos/{cenario.Casas[0].Id}/status", new { status = "falado" })).EnsureSuccessStatusCode();
        (await visitante.PutAsJsonAsync($"/api/enderecos/{cenario.Casas[1].Id}/status", new { status = "cartas" })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/enderecos/{cenario.Casas[2].Id}/bloquear", null)).EnsureSuccessStatusCode();

        // Totais esperados contando todas as casas do banco (outros testes também criam casas).
        var antes = await admin.GetJsonAsync<List<EnderecoPainelResponse>>("/api/enderecos");
        var bloqueadas = antes.Count(c => c.IsBloqueado || c.Status == "bloqueado");
        var faladas = antes.Count(c => !c.IsBloqueado && c.Status == "falado");
        var cartas = antes.Count(c => !c.IsBloqueado && c.Status == "cartas");

        var resposta = await admin.PostAsync("/api/ciclos/encerrar", null);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var encerramento = await resposta.LerAsync<EncerramentoCicloResponse>();

        Assert.Equal(antes.Count, encerramento.Ciclo.TotalCasas);
        Assert.Equal(faladas, encerramento.Ciclo.TotalFalados);
        Assert.Equal(cartas, encerramento.Ciclo.TotalCartas);
        Assert.Equal(bloqueadas, encerramento.Ciclo.TotalBloqueados);
        Assert.Equal(antes.Count - faladas - cartas - bloqueadas, encerramento.Ciclo.TotalNaoFalados);

        var depois = await api.CriarCliente().GetJsonAsync<QuadraDetalheResponse>($"/api/quadras/{cenario.QuadraId}");
        // Falado e cartas voltam a livre; a casa bloqueada continua bloqueada.
        string StatusDe(int indice) => depois.Enderecos.Single(e => e.Id == cenario.Casas[indice].Id).Status;
        Assert.Equal(["livre", "livre", "bloqueado", "livre"], Enumerable.Range(0, 4).Select(StatusDe));

        var naoFaladas = await admin.GetJsonAsync<List<CasaDoCicloResponse>>($"/api/ciclos/{encerramento.Ciclo.Id}/nao-faladas");
        var doCenario = naoFaladas.Where(c => c.Rua == "Rua do Ciclo").Select(c => c.Numero).Order().ToList();
        Assert.Equal(["3", "4"], doCenario); // como no site antigo: não falada inclui a bloqueada (o status vai junto)

        var historico = await api.ConsultarAsync<long>($"select count(*) from historico_casas where ciclo_id = '{encerramento.Ciclo.Id}'");
        Assert.Equal(antes.Count, historico);
    }
}

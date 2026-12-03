using System.Net;
using Territorios.IntegrationTests.Infra;
using Territorios.Shared.Responses;

namespace Territorios.IntegrationTests;

[Collection(ColecaoApi.Nome)]
public sealed class CasasTests(ApiFactory api)
{
    [Fact]
    public async Task Visitante_marca_casa_livre_mas_nao_desmarca()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var cenario = await Cenario.MontarAsync(admin);
        var casa = cenario.Casas[0];
        var visitante = api.CriarCliente();

        var marcada = await visitante.PutAsJsonAsync($"/api/enderecos/{casa.Id}/status", new { status = "falado" });
        Assert.Equal(HttpStatusCode.OK, marcada.StatusCode);
        var resposta = await marcada.LerAsync<EnderecoResponse>();
        Assert.Equal("falado", resposta.Status);
        Assert.NotNull(resposta.DataVisita);

        var desmarcar = await visitante.PutAsJsonAsync($"/api/enderecos/{casa.Id}/status", new { status = "livre" });
        Assert.Equal(HttpStatusCode.Forbidden, desmarcar.StatusCode);
        Assert.Equal("CASA_JA_MARCADA", await desmarcar.CodigoErroAsync());

        var peloAdmin = await (await admin.PutAsJsonAsync($"/api/enderecos/{casa.Id}/status", new { status = "livre" }))
            .LerAsync<EnderecoResponse>();
        Assert.Equal("livre", peloAdmin.Status);
        Assert.Null(peloAdmin.DataVisita);
    }

    [Fact]
    public async Task Casa_bloqueada_so_volta_pelo_liberar()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var casa = (await Cenario.MontarAsync(admin)).Casas[1];

        (await admin.PostAsync($"/api/enderecos/{casa.Id}/bloquear", null)).EnsureSuccessStatusCode();

        var marcar = await api.CriarCliente().PutAsJsonAsync($"/api/enderecos/{casa.Id}/status", new { status = "falado" });
        Assert.Equal(HttpStatusCode.Conflict, marcar.StatusCode);
        Assert.Equal("CASA_BLOQUEADA", await marcar.CodigoErroAsync());

        var assistente = await api.EntrarComoAsync(Papel.Assistente);
        Assert.Equal(HttpStatusCode.NoContent, (await assistente.PostAsync($"/api/enderecos/{casa.Id}/liberar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await api.CriarCliente().PutAsJsonAsync($"/api/enderecos/{casa.Id}/status", new { status = "cartas" })).StatusCode);
    }

    [Fact]
    public async Task Status_antigo_do_supabase_e_recusado_na_validacao()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var casa = (await Cenario.MontarAsync(admin)).Casas[0];

        var resposta = await admin.PutAsJsonAsync($"/api/enderecos/{casa.Id}/status", new { status = "false" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("DADOS_INVALIDOS", await resposta.CodigoErroAsync());
        Assert.Contains("Formato inválido.", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Casas_novas_reaproveitam_o_nome_da_rua_e_seguem_a_ordem_dela()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var cenario = await Cenario.MontarAsync(admin, "Rua Principal", "10", "12");
        var url = $"/api/quadras/{cenario.QuadraId}/enderecos";

        // Rua nunca reordenada: a casa nova fica sem ordem (0) e aparece pelo número.
        var semOrdem = Assert.Single(await (await admin.PostAsJsonAsync(url,
            new { rua = "rua principal", numeros = new[] { "8" } })).LerAsync<List<EnderecoResponse>>());
        Assert.Equal("Rua Principal", semOrdem.Rua);
        Assert.Equal(0, semOrdem.Ordem);
        Assert.Equal(cenario.Casas[0].OrdemRua, semOrdem.OrdemRua);

        // Depois de arrumada à mão, as novas entram no fim.
        var ids = cenario.Casas.Select(c => c.Id).Append(semOrdem.Id).ToArray();
        (await admin.PutAsJsonAsync($"/api/quadras/{cenario.QuadraId}/ordem-casas", new { ids })).EnsureSuccessStatusCode();
        var noFim = Assert.Single(await (await admin.PostAsJsonAsync(url,
            new { rua = "Rua Principal", numeros = new[] { "14" } })).LerAsync<List<EnderecoResponse>>());
        Assert.Equal(4, noFim.Ordem);
    }

    [Fact]
    public async Task Reordenar_ruas_e_casas_fica_gravado()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var cenario = await Cenario.MontarAsync(admin, "Rua A", "1", "2", "3");
        (await admin.PostAsJsonAsync($"/api/quadras/{cenario.QuadraId}/enderecos", new { rua = "Rua B", numeros = new[] { "7" } }))
            .EnsureSuccessStatusCode();

        var idsInvertidos = cenario.Casas.Select(c => c.Id).Reverse().ToArray();
        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.PutAsJsonAsync($"/api/quadras/{cenario.QuadraId}/ordem-casas", new { ids = idsInvertidos })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.PutAsJsonAsync($"/api/quadras/{cenario.QuadraId}/ordem-ruas", new { ruas = new[] { "Rua B", "Rua A" } })).StatusCode);

        var quadra = await api.CriarCliente().GetJsonAsync<QuadraDetalheResponse>($"/api/quadras/{cenario.QuadraId}");
        var naOrdem = quadra.Enderecos.OrderBy(e => e.OrdemRua).ThenBy(e => e.Ordem).Select(e => $"{e.Rua} {e.Numero}");
        Assert.Equal(["Rua B 7", "Rua A 3", "Rua A 2", "Rua A 1"], naOrdem);
    }

    [Fact]
    public async Task Lista_de_ruas_com_repeticao_e_recusada()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var cenario = await Cenario.MontarAsync(admin);

        var resposta = await admin.PutAsJsonAsync($"/api/quadras/{cenario.QuadraId}/ordem-ruas",
            new { ruas = new[] { "Rua das Flores", "Rua das Flores" } });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}

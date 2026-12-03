using System.Net;
using Microsoft.AspNetCore.Hosting;
using Territorios.IntegrationTests.Infra;
using Territorios.Shared.Responses;

namespace Territorios.IntegrationTests;

[Collection(ColecaoApi.Nome)]
public sealed class AcessoTests(ApiFactory api)
{
    [Fact]
    public async Task Login_ignora_maiusculas_e_cria_cookie_HttpOnly()
    {
        var cliente = api.CriarCliente();

        var resposta = await cliente.PostAsJsonAsync("/api/auth/entrar",
            new { login = "  ADMIN.Teste ", senha = ApiFactory.SenhaAdmin });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var cookie = Assert.Single(resposta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("territorios.sessao="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);

        var sessao = await cliente.GetJsonAsync<SessaoResponse>("/api/auth/eu");
        Assert.True(sessao.Autenticado);
        Assert.Equal("admin", sessao.Usuario!.Tipo);
    }

    [Fact]
    public async Task Senha_errada_e_login_inexistente_dao_a_mesma_resposta()
    {
        var cliente = api.CriarCliente();

        var senhaErrada = await cliente.PostAsJsonAsync("/api/auth/entrar", new { login = ApiFactory.LoginAdmin, senha = "errada-123" });
        var inexistente = await cliente.PostAsJsonAsync("/api/auth/entrar", new { login = "fulano.que.nao.existe", senha = "errada-123" });

        Assert.Equal(HttpStatusCode.Unauthorized, senhaErrada.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal(await senhaErrada.Content.ReadAsStringAsync(), await inexistente.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sair_encerra_a_sessao()
    {
        var cliente = await api.EntrarComoAsync(Papel.Assistente);

        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsync("/api/auth/sair", null)).StatusCode);
        Assert.False((await cliente.GetJsonAsync<SessaoResponse>("/api/auth/eu")).Autenticado);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/enderecos")).StatusCode);
    }

    [Fact]
    public async Task Primeiro_admin_e_recusado_quando_ja_existe_usuario()
    {
        var situacao = await api.CriarCliente().GetJsonAsync<SituacaoAcessoResponse>("/api/auth/situacao");
        Assert.False(situacao.PrimeiroAcesso);

        var resposta = await api.CriarCliente().PostAsJsonAsync("/api/auth/primeiro-admin",
            new { nome = "Invasor", login = "invasor", senha = "senha-qualquer-1" });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("PRIMEIRO_ACESSO_JA_FEITO", await resposta.CodigoErroAsync());
    }

    [Fact]
    public async Task Nenhuma_resposta_de_usuarios_traz_senha_ou_hash()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var criado = await admin.PostAsJsonAsync("/api/usuarios",
            new { nome = "Novo Assistente", login = "Novo.Assistente", senha = "senha-secreta-9", tipo = "assistente" });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);

        var corpo = await (await admin.GetAsync("/api/usuarios")).Content.ReadAsStringAsync();

        Assert.Contains("\"novo.assistente\"", corpo);
        Assert.DoesNotContain("senha", corpo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", corpo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("AQAAAA", corpo);

        // E no banco a senha só existe como hash PBKDF2.
        var hash = await api.ConsultarAsync<string>("select senha_hash from usuarios where login = 'novo.assistente'");
        Assert.StartsWith("AQAAAAIA", hash);
        Assert.DoesNotContain("senha-secreta-9", hash);
    }

    [Fact]
    public async Task Rebaixar_usuario_derruba_a_sessao_dele_na_hora()
    {
        var admin = await api.EntrarComoAsync(Papel.Admin);
        var criado = await (await admin.PostAsJsonAsync("/api/usuarios",
            new { nome = "Temporario", login = "temporario", senha = "senha-temporaria-1", tipo = "admin" })).LerAsync<IdResponse>();

        var temporario = api.CriarCliente();
        (await temporario.PostAsJsonAsync("/api/auth/entrar", new { login = "temporario", senha = "senha-temporaria-1" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await temporario.GetAsync("/api/usuarios")).StatusCode);

        (await admin.PutAsJsonAsync($"/api/usuarios/{criado.Id}",
            new { nome = "Temporario", login = "temporario", tipo = "assistente" })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await temporario.GetAsync("/api/usuarios")).StatusCode);
    }

    [Fact]
    public async Task Muitas_tentativas_de_login_sao_barradas()
    {
        await using var limitada = api.WithWebHostBuilder(b => b.UseSetting("LimitesRequisicao:TentativasLogin", "3"));
        var cliente = limitada.CreateClient();

        HttpResponseMessage? ultima = null;
        for (var i = 0; i < 4; i++)
            ultima = await cliente.PostAsJsonAsync("/api/auth/entrar", new { login = "alguem", senha = "errada-123" });

        Assert.Equal(HttpStatusCode.TooManyRequests, ultima!.StatusCode);
        Assert.Equal("MUITAS_TENTATIVAS", await ultima.CodigoErroAsync());
    }
}

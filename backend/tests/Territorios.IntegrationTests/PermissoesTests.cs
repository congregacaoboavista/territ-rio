using System.Net;
using System.Text;
using Territorios.IntegrationTests.Infra;

namespace Territorios.IntegrationTests;

/// <summary>
/// Matriz de quem pode chamar cada rota. A autorização roda antes da validação
/// e da busca no banco, então ids aleatórios e corpos vazios bastam: o que importa
/// é receber (ou não) 401/403.
/// </summary>
[Collection(ColecaoApi.Nome)]
public sealed class PermissoesTests(ApiFactory api)
{
    private const string Id = "00000000-0000-0000-0000-000000000001";

    public enum Acesso
    {
        Publico,
        Logado,
        Admin,
    }

    public static TheoryData<string, string, Acesso> Rotas => new()
    {
        { "GET", "/api/auth/situacao", Acesso.Publico },
        { "GET", "/api/territorios/resumo", Acesso.Publico },
        { "GET", $"/api/territorios/{Id}/resumo", Acesso.Publico },
        { "GET", $"/api/quadras/{Id}", Acesso.Publico },
        { "PUT", $"/api/enderecos/{Id}/status", Acesso.Publico },

        { "GET", "/api/territorios", Acesso.Logado },
        { "GET", "/api/quadras", Acesso.Logado },
        { "GET", "/api/enderecos", Acesso.Logado },
        { "POST", $"/api/enderecos/{Id}/liberar", Acesso.Logado },
        { "GET", "/api/designacoes/painel", Acesso.Logado },
        { "POST", "/api/designacoes", Acesso.Logado },
        { "PUT", "/api/designacoes/mapa", Acesso.Logado },
        { "GET", "/api/gerenciamento", Acesso.Logado },
        { "POST", "/api/gerenciamento/trabalhos", Acesso.Logado },
        { "POST", "/api/responsaveis", Acesso.Logado },
        { "GET", "/api/ciclos", Acesso.Logado },
        { "GET", "/api/ciclos/estatisticas-casas", Acesso.Logado },

        { "POST", "/api/territorios", Acesso.Admin },
        { "PUT", $"/api/territorios/{Id}", Acesso.Admin },
        { "DELETE", $"/api/territorios/{Id}", Acesso.Admin },
        { "POST", "/api/quadras", Acesso.Admin },
        { "DELETE", $"/api/quadras/{Id}", Acesso.Admin },
        { "POST", $"/api/quadras/{Id}/enderecos", Acesso.Admin },
        { "PUT", $"/api/quadras/{Id}/ordem-ruas", Acesso.Admin },
        { "PUT", $"/api/quadras/{Id}/ordem-casas", Acesso.Admin },
        { "DELETE", $"/api/quadras/{Id}/ruas?nome=x", Acesso.Admin },
        { "PUT", $"/api/enderecos/{Id}", Acesso.Admin },
        { "POST", $"/api/enderecos/{Id}/bloquear", Acesso.Admin },
        { "DELETE", $"/api/enderecos/{Id}", Acesso.Admin },
        { "GET", "/api/usuarios", Acesso.Admin },
        { "POST", "/api/usuarios", Acesso.Admin },
        { "DELETE", $"/api/usuarios/{Id}", Acesso.Admin },
    };

    [Theory]
    [MemberData(nameof(Rotas))]
    public async Task Cada_papel_so_chega_onde_pode(string metodo, string url, Acesso exigido)
    {
        var visitante = await StatusAsync(Papel.Visitante, metodo, url);
        var assistente = await StatusAsync(Papel.Assistente, metodo, url);
        var admin = await StatusAsync(Papel.Admin, metodo, url);

        Assert.True(exigido == Acesso.Publico ? Passou(visitante) : visitante == HttpStatusCode.Unauthorized,
            $"Visitante recebeu {(int)visitante}");
        Assert.True(exigido == Acesso.Admin ? assistente == HttpStatusCode.Forbidden : Passou(assistente),
            $"Assistente recebeu {(int)assistente}");
        Assert.True(Passou(admin), $"Admin recebeu {(int)admin}");
    }

    [Fact]
    public async Task Encerrar_ciclo_e_exclusivo_do_admin()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(Papel.Visitante, "POST", "/api/ciclos/encerrar"));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusAsync(Papel.Assistente, "POST", "/api/ciclos/encerrar"));
    }

    [Fact]
    public async Task Rota_de_api_inexistente_responde_404_em_json_e_nao_a_pagina_do_site()
    {
        var resposta = await api.CriarCliente().GetAsync("/api/nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("ROTA_NAO_ENCONTRADA", await resposta.CodigoErroAsync());
    }

    private static bool Passou(HttpStatusCode status) =>
        status is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);

    private async Task<HttpStatusCode> StatusAsync(Papel papel, string metodo, string url)
    {
        using var cliente = await api.EntrarComoAsync(papel);
        using var pedido = new HttpRequestMessage(new HttpMethod(metodo), url);
        if (metodo is "POST" or "PUT")
            pedido.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        using var resposta = await cliente.SendAsync(pedido);
        return resposta.StatusCode;
    }
}

using Territorios.Shared.Responses;

namespace Territorios.IntegrationTests.Infra;

/// <summary>Cria território, quadra e casas novos para um teste, sem depender de outros testes.</summary>
public static class Cenario
{
    public sealed record Montado(Guid TerritorioId, Guid QuadraId, IReadOnlyList<EnderecoResponse> Casas);

    public static async Task<Montado> MontarAsync(HttpClient admin, string rua = "Rua das Flores", params string[] numeros)
    {
        if (numeros.Length == 0)
            numeros = ["1", "2", "3"];

        var territorio = await (await admin.PostAsJsonAsync("/api/territorios",
            new { nome = $"Território {Random.Shared.Next(100, 999)}", bairro = "Teste" })).LerAsync<IdResponse>();

        var quadra = await (await admin.PostAsJsonAsync("/api/quadras",
            new { territorio_id = territorio.Id, nome = "Quadra 01" })).LerAsync<IdResponse>();

        var resposta = await admin.PostAsJsonAsync($"/api/quadras/{quadra.Id}/enderecos", new { rua, numeros });
        resposta.EnsureSuccessStatusCode();

        return new Montado(territorio.Id, quadra.Id, await resposta.LerAsync<List<EnderecoResponse>>());
    }
}

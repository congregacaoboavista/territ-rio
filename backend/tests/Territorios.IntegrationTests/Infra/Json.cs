using System.Net.Http.Json;
using System.Text.Json;

namespace Territorios.IntegrationTests.Infra;

/// <summary>A API fala JSON em snake_case; os testes leem e escrevem do mesmo jeito.</summary>
public static class Json
{
    public static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static Task<HttpResponseMessage> PostAsJsonAsync<T>(this HttpClient cliente, string url, T corpo) =>
        HttpClientJsonExtensions.PostAsJsonAsync(cliente, url, corpo, Opcoes);

    public static Task<HttpResponseMessage> PutAsJsonAsync<T>(this HttpClient cliente, string url, T corpo) =>
        HttpClientJsonExtensions.PutAsJsonAsync(cliente, url, corpo, Opcoes);

    public static async Task<T> LerAsync<T>(this HttpResponseMessage resposta) =>
        (await resposta.Content.ReadFromJsonAsync<T>(Opcoes))!;

    public static async Task<T> GetJsonAsync<T>(this HttpClient cliente, string url)
    {
        var resposta = await cliente.GetAsync(url);
        resposta.EnsureSuccessStatusCode();
        return await resposta.LerAsync<T>();
    }

    /// <summary>Código de erro ("codigo") de uma resposta ProblemDetails.</summary>
    public static async Task<string?> CodigoErroAsync(this HttpResponseMessage resposta)
    {
        using var documento = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return documento.RootElement.TryGetProperty("codigo", out var codigo) ? codigo.GetString() : null;
    }
}

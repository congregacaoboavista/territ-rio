namespace Territorios.Api.Extensions;

/// <summary>
/// Usado pelo HEALTHCHECK do Docker ("dotnet Territorios.Api.dll --verificar-saude"):
/// a imagem do ASP.NET não tem curl, então o próprio app consulta o /health local.
/// </summary>
internal static class VerificacaoSaude
{
    public const string Argumento = "--verificar-saude";

    public static async Task<int> ExecutarAsync()
    {
        var porta = (Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS") ?? "8080").Split(';', ',')[0];
        using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
        try
        {
            using var resposta = await cliente.GetAsync($"http://localhost:{porta}/health");
            return resposta.IsSuccessStatusCode ? 0 : 1;
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException)
        {
            return 1;
        }
    }
}

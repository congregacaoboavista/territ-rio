using Microsoft.AspNetCore.Diagnostics;
using Territorios.Api.Extensions;
using Territorios.Shared.Errors;

namespace Territorios.Api.Middleware;

/// <summary>
/// Dá um identificador a cada requisição (ou reaproveita o enviado pelo cliente),
/// devolve no cabeçalho e inclui em todos os logs da requisição.
/// </summary>
internal sealed class CorrelationIdMiddleware(RequestDelegate proximo, ILogger<CorrelationIdMiddleware> logger)
{
    public const string Cabecalho = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext contexto)
    {
        var recebido = contexto.Request.Headers[Cabecalho].ToString();
        var id = EhValido(recebido) ? recebido : Guid.NewGuid().ToString("N");

        contexto.TraceIdentifier = id;
        contexto.Response.Headers[Cabecalho] = id;

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await proximo(contexto);
        }
    }

    private static bool EhValido(string valor) =>
        valor.Length is > 0 and <= 64 && valor.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
}

/// <summary>Cabeçalhos de proteção do navegador para a API e para o front.</summary>
internal sealed class CabecalhosSegurancaMiddleware(RequestDelegate proximo, IWebHostEnvironment ambiente)
{
    private const string PoliticaConteudo =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; " +
        "font-src 'self' data:; connect-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    public Task InvokeAsync(HttpContext contexto)
    {
        var cabecalhos = contexto.Response.Headers;
        cabecalhos["X-Content-Type-Options"] = "nosniff";
        cabecalhos["X-Frame-Options"] = "DENY";
        cabecalhos["Referrer-Policy"] = "strict-origin-when-cross-origin";
        cabecalhos["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

        // Em desenvolvimento a documentação da API (Scalar) usa recursos externos.
        if (!ambiente.IsDevelopment())
            cabecalhos["Content-Security-Policy"] = PoliticaConteudo;

        return proximo(contexto);
    }
}

/// <summary>Erro inesperado: registra o detalhe no log e devolve uma mensagem genérica.</summary>
internal sealed class TratamentoErrosHandler(ILogger<TratamentoErrosHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excecao, CancellationToken ct)
    {
        if (excecao is OperationCanceledException && contexto.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Requisição cancelada pelo cliente");
            contexto.Response.StatusCode = 499;
            return true;
        }

        logger.LogError(excecao, "Erro não tratado em {Metodo} {Caminho}", contexto.Request.Method, contexto.Request.Path);

        await RespostasProblema.EscreverAsync(contexto, StatusCodes.Status500InternalServerError,
            CodigosErro.ErroInterno, "Algo deu errado. Tente de novo em instantes.");
        return true;
    }
}

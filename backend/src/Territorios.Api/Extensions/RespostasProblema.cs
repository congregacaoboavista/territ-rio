using Microsoft.AspNetCore.Mvc;
using Territorios.Shared.Errors;

namespace Territorios.Api.Extensions;

/// <summary>
/// Respostas de erro no formato ProblemDetails (RFC 9457), com o campo "codigo"
/// que o front usa para decidir o que fazer. Nunca incluem detalhes internos.
/// </summary>
internal static class RespostasProblema
{
    public const string CampoCodigo = "codigo";

    public static ProblemDetails Criar(int status, string codigo, string mensagem)
    {
        var problema = new ProblemDetails { Status = status, Title = Titulo(status), Detail = mensagem };
        problema.Extensions[CampoCodigo] = codigo;
        return problema;
    }

    public static Task EscreverAsync(HttpContext contexto, int status, string codigo, string mensagem)
    {
        contexto.Response.StatusCode = status;
        return contexto.Response.WriteAsJsonAsync(
            Criar(status, codigo, mensagem), options: null, contentType: "application/problem+json");
    }

    public static int StatusDe(TipoErro tipo) => tipo switch
    {
        TipoErro.Validacao => StatusCodes.Status400BadRequest,
        TipoErro.NaoAutorizado => StatusCodes.Status401Unauthorized,
        TipoErro.Proibido => StatusCodes.Status403Forbidden,
        TipoErro.NaoEncontrado => StatusCodes.Status404NotFound,
        TipoErro.Conflito => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static string Titulo(int status) => status switch
    {
        400 => "Dados inválidos.",
        401 => "Acesso não autorizado.",
        403 => "Acesso negado.",
        404 => "Não encontrado.",
        409 => "Conflito.",
        429 => "Muitas requisições.",
        _ => "Erro interno.",
    };
}

/// <summary>Traduz o Resultado de um caso de uso para a resposta HTTP.</summary>
internal static class ResultadoHttpExtensions
{
    public static IActionResult ParaResposta(this ControllerBase controller, Resultado resultado) =>
        resultado.Sucesso ? controller.NoContent() : Problema(resultado.Erro!);

    public static IActionResult ParaResposta<T>(this ControllerBase controller, Resultado<T> resultado) =>
        resultado.Sucesso ? controller.Ok(resultado.Valor) : Problema(resultado.Erro!);

    public static IActionResult ParaRespostaCriada<T>(this ControllerBase controller, Resultado<T> resultado) =>
        resultado.Sucesso
            ? controller.StatusCode(StatusCodes.Status201Created, resultado.Valor)
            : Problema(resultado.Erro!);

    private static ObjectResult Problema(Erro erro)
    {
        var status = RespostasProblema.StatusDe(erro.Tipo);
        return new ObjectResult(RespostasProblema.Criar(status, erro.Codigo, erro.Mensagem))
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" },
        };
    }
}

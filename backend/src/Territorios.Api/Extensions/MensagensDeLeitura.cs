using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Territorios.Api.Extensions;

/// <summary>
/// Mensagens em português para erros de leitura da requisição (JSON inválido,
/// corpo vazio, valor que não converte). As de validação ficam nos Requests.
/// </summary>
internal static class MensagensDeLeitura
{
    private const string ValorInvalido = "Valor em formato inválido.";

    public static void Traduzir(DefaultModelBindingMessageProvider mensagens)
    {
        mensagens.SetMissingBindRequiredValueAccessor(_ => "Campo obrigatório.");
        mensagens.SetMissingKeyOrValueAccessor(() => "Campo obrigatório.");
        mensagens.SetMissingRequestBodyRequiredValueAccessor(() => "Envie os dados da requisição.");
        mensagens.SetValueMustNotBeNullAccessor(_ => "Campo obrigatório.");
        mensagens.SetAttemptedValueIsInvalidAccessor((_, _) => ValorInvalido);
        mensagens.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => ValorInvalido);
        mensagens.SetUnknownValueIsInvalidAccessor(_ => ValorInvalido);
        mensagens.SetNonPropertyUnknownValueIsInvalidAccessor(() => ValorInvalido);
        mensagens.SetValueIsInvalidAccessor(_ => ValorInvalido);
        mensagens.SetValueMustBeANumberAccessor(_ => "Informe um número.");
        mensagens.SetNonPropertyValueMustBeANumberAccessor(() => "Informe um número.");
    }

    /// <summary>
    /// Erros por campo, sem mensagens de exceção (que podem trazer detalhes internos).
    /// O "$." que o leitor de JSON põe no nome do campo é retirado.
    /// </summary>
    public static Dictionary<string, string[]> Erros(ModelStateDictionary estado) =>
        estado
            .Where(entrada => entrada.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entrada => entrada.Key.StartsWith("$.", StringComparison.Ordinal) ? entrada.Key[2..] : entrada.Key,
                entrada => entrada.Value!.Errors
                    .Select(erro => erro.Exception is not null || string.IsNullOrWhiteSpace(erro.ErrorMessage)
                        ? ValorInvalido
                        : erro.ErrorMessage)
                    .Distinct()
                    .ToArray());
}

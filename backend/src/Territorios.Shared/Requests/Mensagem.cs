namespace Territorios.Shared.Requests;

/// <summary>
/// Mensagens de validação em português. Os erros saem agrupados pelo nome do
/// campo, por isso as mensagens não repetem o nome. Marcadores do DataAnnotations:
/// {1} = máximo (ou mínimo, no MinLength/MaxLength), {2} = mínimo.
/// </summary>
public static class Mensagem
{
    public const string Obrigatorio = "Campo obrigatório.";
    public const string Tamanho = "Deve ter entre {2} e {1} caracteres.";
    public const string TamanhoMaximo = "Deve ter no máximo {1} caracteres.";
    public const string Formato = "Formato inválido.";
    public const string Faixa = "Deve estar entre {1} e {2}.";
    public const string QuantidadeMinima = "Informe pelo menos {1} item.";
    public const string QuantidadeMaxima = "Informe no máximo {1} itens.";
}

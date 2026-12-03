namespace Territorios.Shared.Errors;

public enum TipoErro
{
    Validacao,
    NaoAutorizado,
    Proibido,
    NaoEncontrado,
    Conflito,
}

/// <summary>Erro previsível de um caso de uso. Código é estável (o front pode decidir por ele); mensagem é para a pessoa.</summary>
public sealed record Erro(TipoErro Tipo, string Codigo, string Mensagem)
{
    public static Erro Validacao(string codigo, string mensagem) => new(TipoErro.Validacao, codigo, mensagem);
    public static Erro NaoAutorizado(string codigo, string mensagem) => new(TipoErro.NaoAutorizado, codigo, mensagem);
    public static Erro Proibido(string codigo, string mensagem) => new(TipoErro.Proibido, codigo, mensagem);
    public static Erro NaoEncontrado(string codigo, string mensagem) => new(TipoErro.NaoEncontrado, codigo, mensagem);
    public static Erro Conflito(string codigo, string mensagem) => new(TipoErro.Conflito, codigo, mensagem);
}

/// <summary>Resultado de um caso de uso sem valor de retorno.</summary>
public class Resultado
{
    protected Resultado(Erro? erro) => Erro = erro;

    public Erro? Erro { get; }
    public bool Sucesso => Erro is null;

    public static Resultado Ok() => new(null);
    public static Resultado Falha(Erro erro) => new(erro);

    public static implicit operator Resultado(Erro erro) => Falha(erro);
}

/// <summary>Resultado de um caso de uso com valor de retorno.</summary>
public sealed class Resultado<T> : Resultado
{
    private Resultado(T? valor, Erro? erro) : base(erro) => Valor = valor;

    public T? Valor { get; }

    public static Resultado<T> Ok(T valor) => new(valor, null);
    public static new Resultado<T> Falha(Erro erro) => new(default, erro);

    public static implicit operator Resultado<T>(T valor) => Ok(valor);
    public static implicit operator Resultado<T>(Erro erro) => Falha(erro);
}

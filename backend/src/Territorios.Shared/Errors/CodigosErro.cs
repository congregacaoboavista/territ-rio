namespace Territorios.Shared.Errors;

/// <summary>Códigos de erro devolvidos pela API (campo "codigo" do ProblemDetails).</summary>
public static class CodigosErro
{
    public const string DadosInvalidos = "DADOS_INVALIDOS";
    public const string LoginInvalido = "LOGIN_INVALIDO";
    public const string SessaoNecessaria = "SESSAO_NECESSARIA";
    public const string AcessoNegado = "ACESSO_NEGADO";
    public const string PrimeiroAcessoJaFeito = "PRIMEIRO_ACESSO_JA_FEITO";
    public const string LoginEmUso = "LOGIN_EM_USO";
    public const string UltimoAdmin = "ULTIMO_ADMIN";
    public const string ProprioUsuario = "PROPRIO_USUARIO";

    public const string TerritorioNaoEncontrado = "TERRITORIO_NAO_ENCONTRADO";
    public const string QuadraNaoEncontrada = "QUADRA_NAO_ENCONTRADA";
    public const string EnderecoNaoEncontrado = "ENDERECO_NAO_ENCONTRADO";
    public const string ResponsavelNaoEncontrado = "RESPONSAVEL_NAO_ENCONTRADO";
    public const string DesignacaoNaoEncontrada = "DESIGNACAO_NAO_ENCONTRADA";
    public const string TrabalhoNaoEncontrado = "TRABALHO_NAO_ENCONTRADO";
    public const string CicloNaoEncontrado = "CICLO_NAO_ENCONTRADO";
    public const string UsuarioNaoEncontrado = "USUARIO_NAO_ENCONTRADO";
    public const string RuaNaoEncontrada = "RUA_NAO_ENCONTRADA";

    public const string CasaBloqueada = "CASA_BLOQUEADA";
    public const string CasaJaMarcada = "CASA_JA_MARCADA";
    public const string TerritorioJaDesignado = "TERRITORIO_JA_DESIGNADO";
    public const string ResponsavelInativo = "RESPONSAVEL_INATIVO";

    public const string RotaNaoEncontrada = "ROTA_NAO_ENCONTRADA";
    public const string MuitasTentativas = "MUITAS_TENTATIVAS";
    public const string ErroInterno = "ERRO_INTERNO";
}

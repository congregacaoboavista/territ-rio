namespace Territorios.Shared.Responses;

// A API serializa em snake_case: TerritorioId -> "territorio_id", IsBloqueado -> "is_bloqueado".

public sealed record IdResponse(Guid Id);

// ---------------------------------------------------------------- Acesso
public sealed record UsuarioSessaoResponse(Guid Id, string Nome, string Login, string Tipo);

public sealed record SessaoResponse(bool Autenticado, UsuarioSessaoResponse? Usuario);

public sealed record SituacaoAcessoResponse(bool PrimeiroAcesso);

public sealed record UsuarioResponse(Guid Id, string Nome, string Login, string Tipo, DateTime CreatedAt);

// ---------------------------------------------------------------- Territórios, quadras e casas
public sealed record TerritorioResponse(Guid Id, string Nome, string? Bairro);

public sealed record SituacaoCasaResponse(string Status, bool IsBloqueado);

public sealed record QuadraResumoResponse(Guid Id, string Nome, IReadOnlyList<SituacaoCasaResponse> Enderecos);

public sealed record TerritorioResumoResponse(Guid Id, string Nome, string? Bairro, IReadOnlyList<QuadraResumoResponse> Quadras);

public sealed record QuadraResponse(Guid Id, string Nome, Guid? TerritorioId);

public sealed record EnderecoResponse(
    Guid Id,
    Guid? QuadraId,
    string Rua,
    string Numero,
    string Status,
    DateOnly? DataVisita,
    bool IsBloqueado,
    long OrdemRua,
    int Ordem);

public sealed record QuadraDetalheResponse(
    Guid Id,
    string Nome,
    Guid? TerritorioId,
    TerritorioResponse? Territorio,
    IReadOnlyList<EnderecoResponse> Enderecos);

public sealed record NomeResponse(string? Nome);

public sealed record LocalizacaoQuadraResponse(string? Nome, NomeResponse Territorio);

/// <summary>Casa com os nomes da quadra e do território (painel administrativo).</summary>
public sealed record EnderecoPainelResponse(
    Guid Id,
    Guid? QuadraId,
    string Rua,
    string Numero,
    string Status,
    DateOnly? DataVisita,
    bool IsBloqueado,
    long OrdemRua,
    int Ordem,
    LocalizacaoQuadraResponse Quadra);

public sealed record ProgressoCasaResponse(Guid? QuadraId, string Status, bool IsBloqueado);

// ---------------------------------------------------------------- Designações
public sealed record ResponsavelResponse(
    Guid Id,
    string Nome,
    string Tipo,
    string Cor,
    int Ordem,
    bool Ativo,
    short? DiaSemana,
    DateTime CreatedAt);

public sealed record DesignacaoResponse(
    Guid Id,
    Guid TerritorioId,
    Guid? ResponsavelId,
    string TerritorioNome,
    string ResponsavelNome,
    string? ResponsavelCor,
    DateOnly DataDesignacao,
    DateOnly? DataDevolucao,
    string? Observacao,
    DateTime CreatedAt);

public sealed record RegiaoMapaResponse(Guid TerritorioId, decimal X, decimal Y, decimal W, decimal H);

public sealed record PainelDesignacoesResponse(
    IReadOnlyList<TerritorioResponse> Territorios,
    IReadOnlyList<QuadraResponse> Quadras,
    IReadOnlyList<ResponsavelResponse> Responsaveis,
    IReadOnlyList<DesignacaoResponse> Designacoes,
    IReadOnlyList<RegiaoMapaResponse> Mapa);

public sealed record DesignacaoCriadaResponse(Guid Id, int QuadrasRegistradas);

// ---------------------------------------------------------------- Gerenciamento
public sealed record TrabalhoResponse(
    Guid Id,
    Guid TerritorioId,
    Guid QuadraId,
    Guid? ResponsavelId,
    Guid? DesignacaoId,
    string TerritorioNome,
    string QuadraNome,
    string ResponsavelNome,
    string? ResponsavelCor,
    DateOnly Data,
    string? Observacao);

public sealed record PainelGerenciamentoResponse(
    IReadOnlyList<TerritorioResponse> Territorios,
    IReadOnlyList<QuadraResponse> Quadras,
    IReadOnlyList<ResponsavelResponse> Responsaveis,
    IReadOnlyList<TrabalhoResponse> Trabalhos,
    DateTime? UltimoReset,
    IReadOnlyList<ProgressoCasaResponse> Enderecos);

public sealed record QuantidadeResponse(int Quantidade);

// ---------------------------------------------------------------- Ciclos
public sealed record CicloResponse(
    Guid Id,
    string? Nome,
    DateOnly? DataInicio,
    DateTime DataReset,
    int TotalCasas,
    int TotalFalados,
    int TotalCartas,
    int TotalNaoFalados,
    int TotalBloqueados,
    string? Observacao);

public sealed record EncerramentoCicloResponse(CicloResponse Ciclo, int CasasZeradas);

public sealed record EstatisticaCasaResponse(
    Guid EnderecoId,
    string? TerritorioNome,
    string? QuadraNome,
    string? Rua,
    string? Numero,
    long CiclosRegistrados,
    long CiclosFalados,
    long CiclosSemFalar,
    decimal? PctSemFalar,
    DateOnly? UltimaVezFalado);

public sealed record CasaDoCicloResponse(
    string? TerritorioNome,
    string? QuadraNome,
    string? Rua,
    string? Numero,
    string? Status,
    bool Falado);

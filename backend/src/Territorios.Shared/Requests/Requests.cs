using System.ComponentModel.DataAnnotations;
using Territorios.Shared.Constants;

namespace Territorios.Shared.Requests;

// ---------------------------------------------------------------- Acesso
public sealed record EntrarRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(100, ErrorMessage = Mensagem.TamanhoMaximo)] string Login,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(200, ErrorMessage = Mensagem.TamanhoMaximo)] string Senha);

public sealed record CriarPrimeiroAdminRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(120, MinimumLength = 2, ErrorMessage = Mensagem.Tamanho)] string Nome,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(100, MinimumLength = 3, ErrorMessage = Mensagem.Tamanho)] string Login,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(200, MinimumLength = 8, ErrorMessage = Mensagem.Tamanho)] string Senha);

// ---------------------------------------------------------------- Usuários
public sealed record CriarUsuarioRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(120, MinimumLength = 2, ErrorMessage = Mensagem.Tamanho)] string Nome,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(100, MinimumLength = 3, ErrorMessage = Mensagem.Tamanho)] string Login,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(200, MinimumLength = 8, ErrorMessage = Mensagem.Tamanho)] string Senha,
    [Required(ErrorMessage = Mensagem.Obrigatorio), RegularExpression(Papeis.Padrao, ErrorMessage = Mensagem.Formato)] string Tipo);

/// <summary>Senha vazia ou nula mantém a senha atual.</summary>
public sealed record AtualizarUsuarioRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(120, MinimumLength = 2, ErrorMessage = Mensagem.Tamanho)] string Nome,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(100, MinimumLength = 3, ErrorMessage = Mensagem.Tamanho)] string Login,
    [Required(ErrorMessage = Mensagem.Obrigatorio), RegularExpression(Papeis.Padrao, ErrorMessage = Mensagem.Formato)] string Tipo,
    [StringLength(200, MinimumLength = 8, ErrorMessage = Mensagem.Tamanho)] string? Senha);

// ---------------------------------------------------------------- Territórios e quadras
public sealed record SalvarTerritorioRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(120, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string Nome,
    [StringLength(120, ErrorMessage = Mensagem.TamanhoMaximo)] string? Bairro);

public sealed record CriarQuadraRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio)] Guid TerritorioId,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(120, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string Nome);

public sealed record RenomearQuadraRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(120, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string Nome);

// ---------------------------------------------------------------- Casas
public sealed record AlterarStatusRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), RegularExpression(StatusEnderecoValores.Padrao, ErrorMessage = Mensagem.Formato)] string Status);

public sealed record EditarEnderecoRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(200, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string Rua,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(30, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string Numero);

/// <summary>Adiciona casas numa rua (nova ou existente), no fim da ordem.</summary>
public sealed record AdicionarCasasRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(200, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string Rua,
    [Required(ErrorMessage = Mensagem.Obrigatorio), MinLength(1, ErrorMessage = Mensagem.QuantidadeMinima), MaxLength(300, ErrorMessage = Mensagem.QuantidadeMaxima)]
    IReadOnlyList<string> Numeros);

public sealed record RenomearRuaRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(200, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string RuaAtual,
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(200, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string RuaNova);

public sealed record OrdemRuasRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), MinLength(1, ErrorMessage = Mensagem.QuantidadeMinima), MaxLength(500, ErrorMessage = Mensagem.QuantidadeMaxima)]
    IReadOnlyList<string> Ruas);

public sealed record OrdemCasasRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), MinLength(1, ErrorMessage = Mensagem.QuantidadeMinima), MaxLength(2000, ErrorMessage = Mensagem.QuantidadeMaxima)]
    IReadOnlyList<Guid> Ids);

// ---------------------------------------------------------------- Designações e mapa
public sealed record DesignarRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio)] Guid TerritorioId,
    [Required(ErrorMessage = Mensagem.Obrigatorio)] Guid ResponsavelId,
    DateOnly? DataDesignacao,
    [StringLength(500, ErrorMessage = Mensagem.TamanhoMaximo)] string? Observacao);

public sealed record RegiaoMapaRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio)] Guid TerritorioId,
    [Range(-50, 150, ErrorMessage = Mensagem.Faixa)] decimal X,
    [Range(-50, 150, ErrorMessage = Mensagem.Faixa)] decimal Y,
    [Range(0, 200, ErrorMessage = Mensagem.Faixa)] decimal W,
    [Range(0, 200, ErrorMessage = Mensagem.Faixa)] decimal H);

public sealed record SalvarMapaRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), MaxLength(1000, ErrorMessage = Mensagem.QuantidadeMaxima)]
    IReadOnlyList<RegiaoMapaRequest> Regioes);

// ---------------------------------------------------------------- Gerenciamento
public sealed record TrabalhoItemRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio)] Guid QuadraId,
    [Required(ErrorMessage = Mensagem.Obrigatorio)] Guid ResponsavelId,
    [Required(ErrorMessage = Mensagem.Obrigatorio)] DateOnly Data);

public sealed record RegistrarTrabalhosRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), MinLength(1, ErrorMessage = Mensagem.QuantidadeMinima), MaxLength(500, ErrorMessage = Mensagem.QuantidadeMaxima)]
    IReadOnlyList<TrabalhoItemRequest> Itens);

public sealed record SalvarResponsavelRequest(
    [Required(ErrorMessage = Mensagem.Obrigatorio), StringLength(120, MinimumLength = 1, ErrorMessage = Mensagem.Tamanho)] string Nome,
    [Range(0, 6, ErrorMessage = Mensagem.Faixa)] short? DiaSemana,
    [Required(ErrorMessage = Mensagem.Obrigatorio), RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = Mensagem.Formato)] string Cor,
    bool Ativo = true);

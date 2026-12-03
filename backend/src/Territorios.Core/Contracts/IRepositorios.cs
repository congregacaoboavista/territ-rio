using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.ValueObjects;

namespace Territorios.Core.Contracts;

public interface IUsuarioRepository
{
    Task<int> ContarAsync(CancellationToken ct);

    /// <summary>Conta com a tabela travada; só faz sentido dentro de uma transação.</summary>
    Task<int> ContarComTravaAsync(CancellationToken ct);

    Task<int> ContarAdminsAsync(CancellationToken ct);
    Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken ct);
    Task<Usuario?> ObterPorLoginAsync(string login, CancellationToken ct);
    Task<bool> LoginEmUsoAsync(string login, Guid? exceto, CancellationToken ct);
    Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct);
    Task InserirAsync(Usuario usuario, CancellationToken ct);
    Task<bool> AtualizarAsync(Usuario usuario, CancellationToken ct);
    Task<bool> ExcluirAsync(Guid id, CancellationToken ct);
}

public interface ITerritorioRepository
{
    Task<IReadOnlyList<Territorio>> ListarAsync(CancellationToken ct);
    Task<Territorio?> ObterPorIdAsync(Guid id, CancellationToken ct);
    Task InserirAsync(Territorio territorio, CancellationToken ct);
    Task<bool> AtualizarAsync(Territorio territorio, CancellationToken ct);
    Task<bool> ExcluirAsync(Guid id, CancellationToken ct);
}

public interface IQuadraRepository
{
    Task<IReadOnlyList<Quadra>> ListarAsync(CancellationToken ct);
    Task<IReadOnlyList<Quadra>> ListarPorTerritorioAsync(Guid territorioId, CancellationToken ct);
    Task<Quadra?> ObterPorIdAsync(Guid id, CancellationToken ct);
    Task InserirAsync(Quadra quadra, CancellationToken ct);
    Task<bool> RenomearAsync(Guid id, string nome, CancellationToken ct);
    Task<bool> ExcluirAsync(Guid id, CancellationToken ct);
}

public interface IEnderecoRepository
{
    Task<IReadOnlyList<Endereco>> ListarAsync(CancellationToken ct);
    Task<IReadOnlyList<Endereco>> ListarPorQuadraAsync(Guid quadraId, CancellationToken ct);
    Task<IReadOnlyList<Endereco>> ListarPorTerritorioAsync(Guid territorioId, CancellationToken ct);
    Task<IReadOnlyList<EnderecoLocalizado>> ListarLocalizadosAsync(CancellationToken ct);

    /// <summary>Lê todas as casas travando as linhas até o fim da transação (usado no encerramento do ciclo).</summary>
    Task<IReadOnlyList<EnderecoLocalizado>> ListarLocalizadosComTravaAsync(CancellationToken ct);

    Task<Endereco?> ObterPorIdAsync(Guid id, CancellationToken ct);
    Task<bool> AtualizarStatusAsync(Guid id, StatusEndereco status, DateOnly? dataVisita, CancellationToken ct);
    Task<bool> AtualizarRuaENumeroAsync(Guid id, string rua, string numero, CancellationToken ct);
    Task<bool> BloquearAsync(Guid id, CancellationToken ct);
    Task<bool> LiberarAsync(Guid id, CancellationToken ct);
    Task<bool> ExcluirAsync(Guid id, CancellationToken ct);
    Task InserirLoteAsync(IReadOnlyCollection<Endereco> enderecos, CancellationToken ct);
    Task<int> RenomearRuaAsync(Guid quadraId, string ruaAtual, string ruaNova, CancellationToken ct);
    Task<int> ExcluirRuaAsync(Guid quadraId, string rua, CancellationToken ct);
    Task<int> ReordenarRuasAsync(Guid quadraId, IReadOnlyList<string> ruasNaOrdem, CancellationToken ct);
    Task<int> ReordenarCasasAsync(Guid quadraId, IReadOnlyList<Guid> idsNaOrdem, CancellationToken ct);
    Task<int> ZerarStatusAsync(IReadOnlyCollection<StatusEndereco> statusParaZerar, CancellationToken ct);
}

public interface IResponsavelRepository
{
    Task<IReadOnlyList<Responsavel>> ListarAsync(bool somenteAtivos, CancellationToken ct);
    Task<Responsavel?> ObterPorIdAsync(Guid id, CancellationToken ct);

    /// <summary>Insere no fim da lista (ordem = maior ordem + 1).</summary>
    Task InserirAsync(Responsavel responsavel, CancellationToken ct);

    Task<bool> AtualizarAsync(Responsavel responsavel, CancellationToken ct);
    Task<bool> ExcluirAsync(Guid id, CancellationToken ct);
}

public interface IDesignacaoRepository
{
    Task<IReadOnlyList<Designacao>> ListarAsync(CancellationToken ct);
    Task<bool> ExisteAbertaParaTerritorioAsync(Guid territorioId, CancellationToken ct);

    /// <summary>Insere a designação. Retorna false se o território já tiver outra aberta.</summary>
    Task<bool> TentarInserirAsync(Designacao designacao, CancellationToken ct);

    Task<bool> DevolverAsync(Guid id, DateOnly dataDevolucao, CancellationToken ct);
    Task<int> DevolverTodasAsync(DateOnly dataDevolucao, CancellationToken ct);
    Task<int> ExcluirAbertasAsync(CancellationToken ct);
    Task<bool> ExcluirAsync(Guid id, CancellationToken ct);
}

public interface ITrabalhoRepository
{
    Task<IReadOnlyList<Trabalho>> ListarAsync(CancellationToken ct);

    /// <summary>Insere ignorando o que já existe para a mesma quadra, responsável e dia.</summary>
    Task<int> InserirIgnorandoRepetidosAsync(IReadOnlyCollection<Trabalho> trabalhos, CancellationToken ct);

    Task<bool> ExcluirAsync(Guid id, CancellationToken ct);
}

public interface ITerritorioMapaRepository
{
    Task<IReadOnlyList<TerritorioMapa>> ListarAsync(CancellationToken ct);
    Task SalvarAsync(IReadOnlyCollection<TerritorioMapa> regioes, CancellationToken ct);
}

public interface ICicloRepository
{
    Task<IReadOnlyList<Ciclo>> ListarAsync(CancellationToken ct);
    Task<DateTime?> ObterDataUltimoResetAsync(CancellationToken ct);
    Task InserirAsync(Ciclo ciclo, CancellationToken ct);
    Task InserirHistoricoAsync(IReadOnlyCollection<HistoricoCasa> casas, CancellationToken ct);
    Task<bool> ExisteAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<EstatisticaCasa>> ListarEstatisticasCasasAsync(int limite, CancellationToken ct);
    Task<IReadOnlyList<HistoricoCasa>> ListarNaoFaladasAsync(Guid cicloId, CancellationToken ct);
}

using Territorios.Core.Entities;
using Territorios.Core.Enums;

namespace Territorios.Core.Regras;

public enum AvaliacaoMudancaStatus
{
    Permitida,
    SemAlteracao,
    CasaBloqueada,
    SomenteAdminAlteraCasaMarcada,
}

/// <summary>Regras de quem pode marcar ou desmarcar uma casa.</summary>
public static class RegrasEndereco
{
    /// <summary>
    /// Qualquer pessoa (inclusive o publicador sem login) marca uma casa livre.
    /// Casa já marcada só a administração altera, para que uma marcação certa
    /// não seja apagada por engano no campo. Casa bloqueada tem ações próprias
    /// (bloquear/liberar) e não muda por aqui.
    /// </summary>
    public static AvaliacaoMudancaStatus AvaliarMudancaStatus(Endereco endereco, StatusEndereco novoStatus, bool ehAdmin)
    {
        if (endereco.EstaBloqueado)
            return AvaliacaoMudancaStatus.CasaBloqueada;

        if (endereco.Status == novoStatus)
            return AvaliacaoMudancaStatus.SemAlteracao;

        if (endereco.Status != StatusEndereco.Livre && !ehAdmin)
            return AvaliacaoMudancaStatus.SomenteAdminAlteraCasaMarcada;

        return AvaliacaoMudancaStatus.Permitida;
    }

    /// <summary>
    /// Posição de uma casa nova na rua. Rua com ordem arrumada à mão: as novas
    /// entram no fim. Rua sem ordem definida (todas com 0): as novas também ficam
    /// com 0 e aparecem pela ordem do número, como as outras.
    /// </summary>
    public static int OrdemDaCasaNova(IReadOnlyCollection<Endereco> casasDaRua, int posicaoNoLote)
    {
        var maiorOrdem = casasDaRua.Count == 0 ? 0 : casasDaRua.Max(e => e.Ordem);
        return maiorOrdem > 0 ? maiorOrdem + 1 + posicaoNoLote : 0;
    }

    /// <summary>Casa marcada guarda a data da visita; casa livre não tem data.</summary>
    public static DateOnly? DataDaVisita(StatusEndereco novoStatus, DateOnly hoje) =>
        novoStatus == StatusEndereco.Livre ? null : hoje;
}

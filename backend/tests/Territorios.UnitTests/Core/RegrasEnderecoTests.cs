using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.Regras;

namespace Territorios.UnitTests.Core;

public sealed class RegrasEnderecoTests
{
    private static Endereco Casa(StatusEndereco status, bool isBloqueado = false) =>
        new() { Id = Guid.NewGuid(), Rua = "Rua A", Numero = "10", Status = status, IsBloqueado = isBloqueado };

    [Theory]
    [InlineData(StatusEndereco.Falado)]
    [InlineData(StatusEndereco.Cartas)]
    [InlineData(StatusEndereco.Bloqueado)]
    public void Visitante_marca_casa_livre(StatusEndereco novo) =>
        Assert.Equal(AvaliacaoMudancaStatus.Permitida, RegrasEndereco.AvaliarMudancaStatus(Casa(StatusEndereco.Livre), novo, ehAdmin: false));

    [Theory]
    [InlineData(StatusEndereco.Falado, StatusEndereco.Livre)]
    [InlineData(StatusEndereco.Falado, StatusEndereco.Cartas)]
    [InlineData(StatusEndereco.Cartas, StatusEndereco.Livre)]
    public void Visitante_nao_altera_casa_ja_marcada(StatusEndereco atual, StatusEndereco novo) =>
        Assert.Equal(
            AvaliacaoMudancaStatus.SomenteAdminAlteraCasaMarcada,
            RegrasEndereco.AvaliarMudancaStatus(Casa(atual), novo, ehAdmin: false));

    [Fact]
    public void Admin_desmarca_casa_ja_marcada() =>
        Assert.Equal(
            AvaliacaoMudancaStatus.Permitida,
            RegrasEndereco.AvaliarMudancaStatus(Casa(StatusEndereco.Falado), StatusEndereco.Livre, ehAdmin: true));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Casa_bloqueada_nao_muda_nem_pelo_admin(bool ehAdmin)
    {
        Assert.Equal(AvaliacaoMudancaStatus.CasaBloqueada,
            RegrasEndereco.AvaliarMudancaStatus(Casa(StatusEndereco.Bloqueado), StatusEndereco.Livre, ehAdmin));
        Assert.Equal(AvaliacaoMudancaStatus.CasaBloqueada,
            RegrasEndereco.AvaliarMudancaStatus(Casa(StatusEndereco.Livre, isBloqueado: true), StatusEndereco.Falado, ehAdmin));
    }

    [Fact]
    public void Mesmo_status_nao_e_alteracao() =>
        Assert.Equal(
            AvaliacaoMudancaStatus.SemAlteracao,
            RegrasEndereco.AvaliarMudancaStatus(Casa(StatusEndereco.Falado), StatusEndereco.Falado, ehAdmin: false));

    [Fact]
    public void Casa_nova_em_rua_sem_ordem_fica_pela_ordem_do_numero()
    {
        var rua = new[] { Casa(StatusEndereco.Livre), Casa(StatusEndereco.Livre) };
        Assert.Equal(0, RegrasEndereco.OrdemDaCasaNova(rua, 0));
        Assert.Equal(0, RegrasEndereco.OrdemDaCasaNova([], 3));
    }

    [Fact]
    public void Casa_nova_em_rua_arrumada_a_mao_entra_no_fim()
    {
        var rua = new[] { Casa(StatusEndereco.Livre), Casa(StatusEndereco.Livre) };
        rua[0].Ordem = 2;
        rua[1].Ordem = 1;

        Assert.Equal(3, RegrasEndereco.OrdemDaCasaNova(rua, 0));
        Assert.Equal(5, RegrasEndereco.OrdemDaCasaNova(rua, 2));
    }

    [Fact]
    public void Casa_livre_nao_guarda_data_de_visita()
    {
        var hoje = new DateOnly(2026, 12, 2);
        Assert.Null(RegrasEndereco.DataDaVisita(StatusEndereco.Livre, hoje));
        Assert.Equal(hoje, RegrasEndereco.DataDaVisita(StatusEndereco.Cartas, hoje));
    }
}

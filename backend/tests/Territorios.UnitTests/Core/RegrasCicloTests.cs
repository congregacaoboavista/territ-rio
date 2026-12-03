using Territorios.Core.Entities;
using Territorios.Core.Enums;
using Territorios.Core.Regras;
using Territorios.Core.ValueObjects;

namespace Territorios.UnitTests.Core;

public sealed class RegrasCicloTests
{
    private static Endereco Casa(StatusEndereco status, bool isBloqueado = false) =>
        new() { Id = Guid.NewGuid(), Rua = "Rua A", Numero = "1", Status = status, IsBloqueado = isBloqueado };

    [Fact]
    public void Totaliza_cada_situacao_uma_vez()
    {
        var casas = new[]
        {
            Casa(StatusEndereco.Livre), Casa(StatusEndereco.Livre),
            Casa(StatusEndereco.Falado), Casa(StatusEndereco.Falado), Casa(StatusEndereco.Falado),
            Casa(StatusEndereco.Cartas),
            Casa(StatusEndereco.Bloqueado),
            Casa(StatusEndereco.Falado, isBloqueado: true), // bloqueio da administração vence o status
        };

        var totais = RegrasCiclo.Totalizar(casas);

        Assert.Equal(new TotaisCiclo(Casas: 8, Falados: 3, Cartas: 1, Bloqueados: 2, NaoFalados: 2), totais);
    }

    [Fact]
    public void Encerramento_zera_so_falado_e_cartas() =>
        Assert.Equal([StatusEndereco.Falado, StatusEndereco.Cartas], RegrasCiclo.StatusZeradosNoEncerramento);

    [Fact]
    public void Foto_de_casa_bloqueada_registra_bloqueado_e_nao_falada()
    {
        var cicloId = Guid.NewGuid();
        var casa = new EnderecoLocalizado(Casa(StatusEndereco.Falado, isBloqueado: true), "Quadra 01", "Território 17");

        var foto = RegrasCiclo.FotografarCasa(cicloId, casa);

        Assert.Equal(cicloId, foto.CicloId);
        Assert.Equal(casa.Endereco.Id, foto.EnderecoId);
        Assert.Equal("bloqueado", foto.Status);
        Assert.False(foto.Falado);
        Assert.Equal("Território 17", foto.TerritorioNome);
        Assert.Equal("Quadra 01", foto.QuadraNome);
    }

    [Theory]
    [InlineData(StatusEndereco.Falado, "falado", true)]
    [InlineData(StatusEndereco.Cartas, "cartas", true)]
    [InlineData(StatusEndereco.Livre, "livre", false)]
    public void Foto_registra_status_e_se_foi_falada(StatusEndereco status, string esperado, bool falada)
    {
        var foto = RegrasCiclo.FotografarCasa(Guid.NewGuid(), new EnderecoLocalizado(Casa(status), null, null));

        Assert.Equal(esperado, foto.Status);
        Assert.Equal(falada, foto.Falado);
    }
}

using Microsoft.Extensions.Options;
using Territorios.Application.Abstractions;
using Territorios.UnitTests.Apoio;

namespace Territorios.UnitTests.Application;

public sealed class RelogioTests
{
    [Fact]
    public void Hoje_usa_o_fuso_de_Brasilia_e_nao_UTC()
    {
        // 01:30 em UTC do dia 2 ainda é 22:30 do dia 1 em São Paulo. O site antigo gravava o dia seguinte.
        var tempo = Dubles.TempoEm(new DateTimeOffset(2026, 12, 2, 1, 30, 0, TimeSpan.Zero));
        var relogio = new Relogio(tempo, Options.Create(new CongregacaoOptions()));

        Assert.Equal(new DateOnly(2026, 12, 1), relogio.Hoje());
        Assert.Equal(new DateTime(2026, 12, 2, 1, 30, 0, DateTimeKind.Utc), relogio.AgoraUtc());
    }

    [Fact]
    public void Fuso_desconhecido_cai_para_UTC_menos_3()
    {
        var tempo = Dubles.TempoEm(new DateTimeOffset(2026, 12, 2, 2, 0, 0, TimeSpan.Zero));
        var relogio = new Relogio(tempo, Options.Create(new CongregacaoOptions { FusoHorario = "Fuso/Inexistente" }));

        Assert.Equal(new DateOnly(2026, 12, 1), relogio.Hoje());
    }
}

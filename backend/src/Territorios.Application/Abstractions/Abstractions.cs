using Microsoft.Extensions.Options;

namespace Territorios.Application.Abstractions;

/// <summary>Quem está fazendo a requisição. Implementado pela Api a partir do cookie de sessão.</summary>
public interface IUsuarioAtual
{
    Guid? Id { get; }
    bool Autenticado { get; }
    bool EhAdmin { get; }
}

/// <summary>Configurações da congregação usadas pelos casos de uso.</summary>
public sealed class CongregacaoOptions
{
    public const string Secao = "Congregacao";

    /// <summary>Fuso usado para saber qual é o dia de "hoje" (data da visita, designação, devolução).</summary>
    public string FusoHorario { get; set; } = "America/Sao_Paulo";
}

/// <summary>Data e hora no fuso da congregação.</summary>
public interface IRelogio
{
    DateOnly Hoje();
    DateTime AgoraUtc();
}

internal sealed class Relogio(TimeProvider tempo, IOptions<CongregacaoOptions> opcoes) : IRelogio
{
    private readonly TimeZoneInfo _fuso = ObterFuso(opcoes.Value.FusoHorario);

    public DateOnly Hoje() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(tempo.GetUtcNow(), _fuso).DateTime);

    public DateTime AgoraUtc() => tempo.GetUtcNow().UtcDateTime;

    private static TimeZoneInfo ObterFuso(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            // Sem base de fusos no sistema: Brasília não tem horário de verão desde 2019.
            return TimeZoneInfo.CreateCustomTimeZone("Brasilia", TimeSpan.FromHours(-3), "Brasília", "Brasília");
        }
    }
}

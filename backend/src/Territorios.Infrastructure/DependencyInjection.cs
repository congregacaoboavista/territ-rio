using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using Territorios.Core.Contracts;
using Territorios.Infrastructure.Persistence;
using Territorios.Infrastructure.Persistence.Repositories;
using Territorios.Infrastructure.Seguranca;

namespace Territorios.Infrastructure;

public static class DependencyInjection
{
    public const string NomeConnectionString = "Territorios";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(NomeConnectionString);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"Configure a connection string 'ConnectionStrings:{NomeConnectionString}' (veja o README).");

        DapperConfiguracao.Configurar();

        services.AddSingleton(_ => CriarFonteDeDados(connectionString));
        services.AddScoped<ConexaoBanco>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<ITerritorioRepository, TerritorioRepository>();
        services.AddScoped<IQuadraRepository, QuadraRepository>();
        services.AddScoped<IEnderecoRepository, EnderecoRepository>();
        services.AddScoped<IResponsavelRepository, ResponsavelRepository>();
        services.AddScoped<IDesignacaoRepository, DesignacaoRepository>();
        services.AddScoped<ITrabalhoRepository, TrabalhoRepository>();
        services.AddScoped<ITerritorioMapaRepository, TerritorioMapaRepository>();
        services.AddScoped<ICicloRepository, CicloRepository>();

        services.AddSingleton<ISenhaHasher, SenhaHasher>();

        services.AddHealthChecks().AddCheck<BancoHealthCheck>("banco");

        return services;
    }

    private static NpgsqlDataSource CriarFonteDeDados(string connectionString)
    {
        var opcoes = new NpgsqlConnectionStringBuilder(connectionString);

        // O sistema não usa Kerberos. Sem isto o Npgsql tenta carregar a biblioteca
        // GSSAPI a cada conexão e enche o log de erro no Linux/Docker.
        if (!connectionString.Contains("GSS", StringComparison.OrdinalIgnoreCase))
            opcoes.GssEncryptionMode = GssEncryptionMode.Disable;

        return new NpgsqlDataSourceBuilder(opcoes.ConnectionString).Build();
    }

    private sealed class BancoHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
        {
            try
            {
                await using var comando = dataSource.CreateCommand("select 1");
                await comando.ExecuteScalarAsync(ct);
                return HealthCheckResult.Healthy();
            }
            catch (Exception ex) when (ex is NpgsqlException or TimeoutException)
            {
                return HealthCheckResult.Unhealthy("Banco de dados indisponível.", ex);
            }
        }
    }
}

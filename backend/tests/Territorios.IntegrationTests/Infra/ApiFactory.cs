using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Territorios.Infrastructure.Seguranca;
using Testcontainers.PostgreSql;

namespace Territorios.IntegrationTests.Infra;

/// <summary>
/// Sobe a API de verdade contra um PostgreSQL 18 descartável (Testcontainers),
/// com o mesmo backend/database/001_schema.sql usado no Docker e na SmarterASP.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SenhaAdmin = "senha-do-admin-1";
    public const string SenhaAssistente = "senha-do-assistente-1";
    public const string LoginAdmin = "admin.teste";
    public const string LoginAssistente = "assistente.teste";

    private readonly PostgreSqlContainer _banco = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("territorios")
        .Build();

    private readonly string _diretorioChaves = Path.Combine(Path.GetTempPath(), "territorios-testes-" + Guid.NewGuid().ToString("N"));

    public string ConnectionString => _banco.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _banco.StartAsync();

        var schema = await File.ReadAllTextAsync(LocalizarSchema());
        var execucao = await _banco.ExecScriptAsync(schema);
        if (execucao.ExitCode != 0)
            throw new InvalidOperationException($"Falha ao aplicar o schema: {execucao.Stderr}");

        await CriarUsuariosAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Territorios", ConnectionString);
        builder.UseSetting("Autenticacao:CookieSomenteHttps", "false");
        builder.UseSetting("DataProtection:Diretorio", _diretorioChaves);
        builder.UseSetting("LimitesRequisicao:TentativasLogin", "1000");
        builder.UseSetting("LimitesRequisicao:MarcacoesPorMinuto", "1000");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    public HttpClient CriarCliente() =>
        CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, AllowAutoRedirect = false });

    public async Task<HttpClient> EntrarComoAsync(Papel papel)
    {
        var cliente = CriarCliente();
        if (papel == Papel.Visitante)
            return cliente;

        var (login, senha) = papel == Papel.Admin ? (LoginAdmin, SenhaAdmin) : (LoginAssistente, SenhaAssistente);
        var resposta = await cliente.PostAsJsonAsync("/api/auth/entrar", new { login, senha });
        resposta.EnsureSuccessStatusCode();
        return cliente;
    }

    public async Task<T> ConsultarAsync<T>(string sql)
    {
        await using var conexao = new NpgsqlConnection(ConnectionString);
        await conexao.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexao);
        return (T)(await comando.ExecuteScalarAsync())!;
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _banco.DisposeAsync();
        if (Directory.Exists(_diretorioChaves))
            Directory.Delete(_diretorioChaves, recursive: true);
    }

    private async Task CriarUsuariosAsync()
    {
        var hasher = new SenhaHasher();
        await using var conexao = new NpgsqlConnection(ConnectionString);
        await conexao.OpenAsync();
        await using var comando = new NpgsqlCommand(
            """
            insert into usuarios (nome, login, senha_hash, tipo) values
              ('Admin de Teste', @loginAdmin, @hashAdmin, 'admin'),
              ('Assistente de Teste', @loginAssistente, @hashAssistente, 'assistente')
            """, conexao);
        comando.Parameters.AddWithValue("loginAdmin", LoginAdmin);
        comando.Parameters.AddWithValue("hashAdmin", hasher.GerarHash(SenhaAdmin));
        comando.Parameters.AddWithValue("loginAssistente", LoginAssistente);
        comando.Parameters.AddWithValue("hashAssistente", hasher.GerarHash(SenhaAssistente));
        await comando.ExecuteNonQueryAsync();
    }

    private static string LocalizarSchema()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            var caminho = Path.Combine(pasta.FullName, "database", "001_schema.sql");
            if (File.Exists(caminho))
                return caminho;
        }

        throw new FileNotFoundException("backend/database/001_schema.sql não encontrado acima da pasta dos testes.");
    }
}

public enum Papel
{
    Visitante,
    Assistente,
    Admin,
}

/// <summary>Todos os testes de integração dividem o mesmo banco e rodam um de cada vez.</summary>
[CollectionDefinition(Nome)]
public sealed class ColecaoApi : ICollectionFixture<ApiFactory>
{
    public const string Nome = "Api";
}

using Npgsql;
using Territorios.Importador.Backup;
using Territorios.Importador.Migracao;
using Territorios.Infrastructure.Seguranca;

// Importa o backup do Supabase (.backup ou .backup.gz) para o banco novo.
//
//   dotnet run -- --arquivo <backup.gz> --destino "<connection string>" [--simular]
//
// O destino também pode vir da variável IMPORTADOR_DESTINO (evita deixar a senha
// do banco no histórico do terminal) e o arquivo de IMPORTADOR_ARQUIVO.
// Com --simular, só lê e confere o backup, sem gravar nada.
// Nunca imprime dados de usuários: só contagens.

using var cancelamento = new CancellationTokenSource();
Console.CancelKeyPress += (_, evento) => { evento.Cancel = true; cancelamento.Cancel(); };
var ct = cancelamento.Token;

try
{
    var argumentos = Argumentos.Ler(args);
    if (!File.Exists(argumentos.Arquivo))
        return Falhar($"Arquivo de backup não encontrado: {argumentos.Arquivo}");

    if (!argumentos.Simular && string.IsNullOrWhiteSpace(argumentos.Destino))
        return Falhar("Informe o banco de destino com --destino ou com a variável IMPORTADOR_DESTINO.");

    await using var banco = argumentos.Simular ? null : NpgsqlDataSource.Create(argumentos.Destino!);
    var gravador = banco is null ? null : new GravadorDestino(banco);

    if (gravador is not null)
    {
        var existentes = await gravador.ContarAsync(ct);
        if (existentes.Values.Any(quantidade => quantidade > 0))
            return Falhar("O banco de destino já tem dados. A importação só roda num banco vazio, para não duplicar nem misturar registros.");
    }

    Console.WriteLine("Lendo o backup...");
    var tabelasDesejadas = GravadorDestino.OrdemDasTabelas.ToHashSet();
    var tabelas = await LeitorBackup.LerAsync(argumentos.Arquivo, tabelasDesejadas, ct);

    var faltando = tabelasDesejadas.Except(tabelas.Keys).ToList();
    if (faltando.Count > 0)
        return Falhar($"O backup não tem as tabelas: {string.Join(", ", faltando)}.");

    Console.WriteLine("Convertendo senhas em hash e normalizando status (pode levar alguns segundos)...");
    var normalizador = new Normalizador(new SenhaHasher());
    foreach (var tabela in tabelas.Values)
        normalizador.Normalizar(tabela);

    if (gravador is null)
    {
        ImprimirContagens(tabelas, destino: null);
        Console.WriteLine("Simulação concluída: nada foi gravado.");
        return 0;
    }

    Console.WriteLine("Gravando no banco de destino (uma única transação)...");
    var gravadas = await gravador.GravarAsync(tabelas, ct);
    ImprimirContagens(tabelas, gravadas);

    var divergentes = tabelas.Where(t => gravadas[t.Key] != t.Value.Linhas.Count).Select(t => t.Key).ToList();
    if (divergentes.Count > 0)
        return Falhar($"Contagem diferente entre origem e destino em: {string.Join(", ", divergentes)}.");

    if (normalizador.SenhasVazias > 0)
        Console.WriteLine($"Atenção: {normalizador.SenhasVazias} usuário(s) estavam sem senha e não conseguirão entrar até um admin definir uma.");

    Console.WriteLine("Importação concluída. Recomendado: trocar a senha de todos os usuários, pois estavam em texto puro no Supabase.");
    return 0;
}
catch (OperationCanceledException)
{
    return Falhar("Importação cancelada. Nada foi gravado.");
}
catch (Exception erro) when (erro is InvalidDataException or ArgumentException or NpgsqlException or IOException)
{
    return Falhar(erro.Message);
}

static void ImprimirContagens(IReadOnlyDictionary<string, TabelaBackup> origem, IReadOnlyDictionary<string, long>? destino)
{
    Console.WriteLine();
    Console.WriteLine($"{"Tabela",-18}{"Backup",8}{(destino is null ? "" : $"{"Banco",8}")}");
    foreach (var nome in GravadorDestino.OrdemDasTabelas)
        Console.WriteLine($"{nome,-18}{origem[nome].Linhas.Count,8}{(destino is null ? "" : $"{destino[nome],8}")}");

    var status = origem["enderecos"].Linhas
        .GroupBy(linha => linha[origem["enderecos"].Colunas.ToList().IndexOf("status")])
        .OrderBy(grupo => grupo.Key)
        .Select(grupo => $"{grupo.Key}={grupo.Count()}");
    Console.WriteLine($"Casas por status: {string.Join(", ", status)}");
    Console.WriteLine();
}

static int Falhar(string mensagem)
{
    Console.Error.WriteLine($"ERRO: {mensagem}");
    return 1;
}

internal sealed record Argumentos(string Arquivo, string? Destino, bool Simular)
{
    public static Argumentos Ler(string[] args)
    {
        string? arquivo = Environment.GetEnvironmentVariable("IMPORTADOR_ARQUIVO");
        string? destino = Environment.GetEnvironmentVariable("IMPORTADOR_DESTINO");
        var simular = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--arquivo": arquivo = Valor(args, ++i, "--arquivo"); break;
                case "--destino": destino = Valor(args, ++i, "--destino"); break;
                case "--simular": simular = true; break;
                default: throw new ArgumentException($"Argumento desconhecido: {args[i]}");
            }
        }

        return new Argumentos(
            arquivo ?? throw new ArgumentException("Informe o backup com --arquivo ou com a variável IMPORTADOR_ARQUIVO."),
            destino,
            simular);
    }

    private static string Valor(string[] args, int indice, string nome) =>
        indice < args.Length ? args[indice] : throw new ArgumentException($"Falta o valor de {nome}.");
}

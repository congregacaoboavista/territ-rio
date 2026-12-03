using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Territorios.Core.Contracts;

namespace Territorios.Infrastructure.Seguranca;

/// <summary>
/// Hash de senha do ASP.NET Core Identity: PBKDF2 com HMAC-SHA512, salt aleatório
/// por senha e 210 mil iterações (recomendação OWASP). O hash não pode ser
/// revertido; a senha só é conferida recalculando o hash.
/// </summary>
public sealed class SenhaHasher : ISenhaHasher
{
    private const int Iteracoes = 210_000;

    // O PasswordHasher não usa o "usuário" no cálculo; o objeto só satisfaz a assinatura.
    private static readonly object Dono = new();

    private readonly PasswordHasher<object> _hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = Iteracoes }));

    public string GerarHash(string senha) => _hasher.HashPassword(Dono, senha);

    public bool Verificar(string hash, string senhaInformada)
    {
        try
        {
            return _hasher.VerifyHashedPassword(Dono, hash, senhaInformada) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

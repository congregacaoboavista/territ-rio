using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Territorios.Api.Authorization;
using Territorios.Api.Middleware;
using Territorios.Application.Abstractions;
using Territorios.Application.Services.Acesso;
using Territorios.Shared.Constants;
using Territorios.Shared.Errors;

namespace Territorios.Api.Extensions;

/// <summary>Limites contra abuso (tentativas de login e marcações sem login).</summary>
public sealed class LimitesRequisicaoOptions
{
    public const string Secao = "LimitesRequisicao";

    public int TentativasLogin { get; set; } = 10;
    public int JanelaLoginMinutos { get; set; } = 5;
    public int MarcacoesPorMinuto { get; set; } = 120;
}

internal static class PoliticasLimite
{
    public const string Login = "login";
    public const string Marcacao = "marcacao";
}

internal static class ConfiguracaoWeb
{
    public const string CookieSessao = "territorios.sessao";

    public static IServiceCollection AddApiWeb(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment ambiente)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioAtual, UsuarioAtualHttp>();

        services.AddControllers(o =>
            {
                MensagensDeLeitura.Traduzir(o.ModelBindingMessageProvider);
                // Os Requests já marcam [Required] com mensagem própria; o implícito do C# sairia em inglês.
                o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            })
            .AddJsonOptions(o =>
            {
                o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
                o.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
                // Erro de JSON mal formado não expõe detalhes internos do serializador.
                o.AllowInputFormatterExceptionMessages = false;
            })
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = contexto =>
            {
                var problema = new ValidationProblemDetails(MensagensDeLeitura.Erros(contexto.ModelState))
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Dados inválidos.",
                    Detail = "Confira os campos e tente de novo.",
                };
                problema.Extensions[RespostasProblema.CampoCodigo] = CodigosErro.DadosInvalidos;
                return new BadRequestObjectResult(problema) { ContentTypes = { "application/problem+json" } };
            });

        services.AddProblemDetails();
        services.AddExceptionHandler<TratamentoErrosHandler>();

        services.AddSessaoPorCookie(configuration);
        services.AddAuthorizationBuilder()
            .AddPolicy(Politicas.Logado, p => p.RequireAuthenticatedUser())
            .AddPolicy(Politicas.Admin, p => p.RequireAuthenticatedUser().RequireRole(Papeis.Admin))
            // Seguro por padrão: o que não disser [AllowAnonymous] exige login.
            .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddLimitesRequisicao(configuration);

        var diretorioChaves = configuration["DataProtection:Diretorio"];
        if (string.IsNullOrWhiteSpace(diretorioChaves))
            diretorioChaves = Path.Combine(ambiente.ContentRootPath, "App_Data", "keys");

        // As chaves que assinam o cookie ficam em disco: reiniciar o servidor não desconecta ninguém.
        services.AddDataProtection()
            .SetApplicationName("territorios")
            .PersistKeysToFileSystem(new DirectoryInfo(diretorioChaves));

        if (ambiente.IsDevelopment())
            services.AddOpenApi();

        return services;
    }

    private static void AddSessaoPorCookie(this IServiceCollection services, IConfiguration configuration)
    {
        var somenteHttps = configuration.GetValue("Autenticacao:CookieSomenteHttps", true);

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.Cookie.Name = CookieSessao;
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = somenteHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
                o.ExpireTimeSpan = TimeSpan.FromHours(24);
                o.SlidingExpiration = false;

                o.Events = new CookieAuthenticationEvents
                {
                    // É uma API: sem redirecionar para página de login, só o código HTTP.
                    OnRedirectToLogin = c => RespostasProblema.EscreverAsync(c.HttpContext, StatusCodes.Status401Unauthorized,
                        CodigosErro.SessaoNecessaria, "Faça login para continuar."),
                    OnRedirectToAccessDenied = c => RespostasProblema.EscreverAsync(c.HttpContext, StatusCodes.Status403Forbidden,
                        CodigosErro.AcessoNegado, "Você não tem permissão para esta ação."),

                    // Usuário excluído ou que mudou de papel perde a sessão na hora.
                    OnValidatePrincipal = async c =>
                    {
                        var id = SessaoUsuario.ObterId(c.Principal);
                        var tipo = SessaoUsuario.ObterTipo(c.Principal);
                        var auth = c.HttpContext.RequestServices.GetRequiredService<IAuthService>();

                        if (id is null || tipo is null
                            || !await auth.SessaoContinuaValidaAsync(id.Value, tipo, c.HttpContext.RequestAborted))
                        {
                            c.RejectPrincipal();
                            await c.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    },
                };
            });
    }

    private static void AddLimitesRequisicao(this IServiceCollection services, IConfiguration configuration)
    {
        var limites = configuration.GetSection(LimitesRequisicaoOptions.Secao).Get<LimitesRequisicaoOptions>()
                      ?? new LimitesRequisicaoOptions();

        services.AddRateLimiter(o =>
        {
            o.OnRejected = (contexto, _) => new ValueTask(RespostasProblema.EscreverAsync(contexto.HttpContext,
                StatusCodes.Status429TooManyRequests, CodigosErro.MuitasTentativas,
                "Muitas tentativas seguidas. Aguarde alguns minutos e tente de novo."));

            o.AddPolicy(PoliticasLimite.Login, http => RateLimitPartition.GetFixedWindowLimiter(
                IpDe(http),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limites.TentativasLogin,
                    Window = TimeSpan.FromMinutes(limites.JanelaLoginMinutos),
                    QueueLimit = 0,
                }));

            o.AddPolicy(PoliticasLimite.Marcacao, http => RateLimitPartition.GetFixedWindowLimiter(
                IpDe(http),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limites.MarcacoesPorMinuto,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
        });
    }

    private static string IpDe(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";
}

using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Net.Http.Headers;
using Scalar.AspNetCore;
using Territorios.Api.Extensions;
using Territorios.Api.Middleware;
using Territorios.Application;
using Territorios.Application.Abstractions;
using Territorios.Infrastructure;
using Territorios.Shared.Errors;

if (args.Contains(VerificacaoSaude.Argumento))
{
    Environment.ExitCode = await VerificacaoSaude.ExecutarAsync();
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<CongregacaoOptions>(builder.Configuration.GetSection(CongregacaoOptions.Secao));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiWeb(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseMiddleware<CabecalhosSegurancaMiddleware>();

if (!app.Environment.IsDevelopment())
    app.UseHsts();
if (app.Configuration.GetValue("Seguranca:RedirecionarHttps", false))
    app.UseHttpsRedirection();

// Front React compilado (wwwroot). Arquivos de /assets têm nome com hash e podem
// ficar em cache para sempre; o index.html nunca, para o celular pegar a versão nova.
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = ArquivosEstaticos.DefinirCache });

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapFallback("/api/{**caminho}", (HttpContext contexto) =>
        RespostasProblema.EscreverAsync(contexto, StatusCodes.Status404NotFound, CodigosErro.RotaNaoEncontrada, "Endereço da API não existe."))
    .AllowAnonymous();

// Qualquer outro caminho é uma tela do React (/quadra/:id, /admin...): devolve o index.html.
app.MapFallbackToFile("index.html", new StaticFileOptions { OnPrepareResponse = ArquivosEstaticos.DefinirCache })
    .AllowAnonymous();

await app.RunAsync();

internal static class ArquivosEstaticos
{
    public static void DefinirCache(StaticFileResponseContext contexto)
    {
        var imutavel = contexto.Context.Request.Path.StartsWithSegments("/assets");
        contexto.Context.Response.Headers[HeaderNames.CacheControl] =
            imutavel ? "public, max-age=31536000, immutable" : "no-cache";
    }
}

public partial class Program;

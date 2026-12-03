using Microsoft.Extensions.DependencyInjection;
using Territorios.Application.Abstractions;
using Territorios.Application.Services.Acesso;
using Territorios.Application.Services.Ciclos;
using Territorios.Application.Services.Designacoes;
using Territorios.Application.Services.Enderecos;
using Territorios.Application.Services.Gerenciamento;
using Territorios.Application.Services.Quadras;
using Territorios.Application.Services.Responsaveis;
using Territorios.Application.Services.Territorios;
using Territorios.Application.Services.Usuarios;

namespace Territorios.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IRelogio, Relogio>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<ITerritorioService, TerritorioService>();
        services.AddScoped<IQuadraService, QuadraService>();
        services.AddScoped<IEnderecoService, EnderecoService>();
        services.AddScoped<IDesignacaoService, DesignacaoService>();
        services.AddScoped<IGerenciamentoService, GerenciamentoService>();
        services.AddScoped<IResponsavelService, ResponsavelService>();
        services.AddScoped<ICicloService, CicloService>();

        return services;
    }
}

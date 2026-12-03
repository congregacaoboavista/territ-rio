using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Territorios.ArchitectureTests;

/// <summary>
/// Garante a direção das dependências entre as camadas:
/// Api → Application → Core ← Infrastructure, e Shared sem depender de ninguém.
/// </summary>
public sealed class CamadasTests
{
    private const string Api = "Territorios.Api";
    private const string Application = "Territorios.Application";
    private const string Core = "Territorios.Core";
    private const string Infrastructure = "Territorios.Infrastructure";
    private const string Shared = "Territorios.Shared";

    private static readonly Assembly AssemblyApi = typeof(Program).Assembly;
    private static readonly Assembly AssemblyApplication = typeof(Application.DependencyInjection).Assembly;
    private static readonly Assembly AssemblyCore = typeof(Core.Entities.Usuario).Assembly;
    private static readonly Assembly AssemblyInfrastructure = typeof(Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly AssemblyShared = typeof(Shared.Errors.Resultado).Assembly;

    private static void Validar(TestResult resultado)
    {
        var violacoes = resultado.FailingTypeNames ?? [];
        Assert.True(resultado.IsSuccessful, $"Tipos fora da regra: {string.Join(", ", violacoes)}");
    }

    [Fact]
    public void Selecoes_das_regras_encontram_tipos()
    {
        // Sem isto, uma regra com seleção vazia passaria sem testar nada.
        Assert.Equal(9, Types.InAssembly(AssemblyApi).That().Inherit(typeof(ControllerBase)).GetTypes().Count());
        Assert.True(Types.InAssembly(AssemblyApplication).That().ResideInNamespaceStartingWith($"{Application}.Services").And().AreClasses().GetTypes().Count() >= 9);
        Assert.True(Types.InAssembly(AssemblyInfrastructure).That().HaveNameEndingWith("Repository").GetTypes().Count() >= 9);
    }

    [Fact]
    public void Core_nao_depende_de_nenhuma_outra_camada_nem_de_banco_ou_web() =>
        Validar(Types.InAssembly(AssemblyCore).ShouldNot()
            .HaveDependencyOnAny(Api, Application, Infrastructure, Shared, "Dapper", "Npgsql", "Microsoft.AspNetCore")
            .GetResult());

    [Fact]
    public void Shared_nao_depende_de_nenhuma_outra_camada() =>
        Validar(Types.InAssembly(AssemblyShared).ShouldNot()
            .HaveDependencyOnAny(Api, Application, Core, Infrastructure, "Dapper", "Npgsql")
            .GetResult());

    [Fact]
    public void Application_nao_conhece_banco_nem_web() =>
        Validar(Types.InAssembly(AssemblyApplication).ShouldNot()
            .HaveDependencyOnAny(Api, Infrastructure, "Dapper", "Npgsql", "Microsoft.AspNetCore")
            .GetResult());

    [Fact]
    public void Infrastructure_nao_depende_da_Application_nem_da_Api() =>
        Validar(Types.InAssembly(AssemblyInfrastructure).ShouldNot()
            .HaveDependencyOnAny(Api, Application)
            .GetResult());

    [Fact]
    public void Controllers_so_falam_com_services_nunca_com_repositorios_ou_banco() =>
        Validar(Types.InAssembly(AssemblyApi).That().Inherit(typeof(ControllerBase)).ShouldNot()
            .HaveDependencyOnAny(Infrastructure, $"{Core}.Contracts", "Dapper", "Npgsql")
            .GetResult());

    [Fact]
    public void Controllers_sao_selados_e_terminam_em_Controller() =>
        Validar(Types.InAssembly(AssemblyApi).That().Inherit(typeof(ControllerBase)).Should()
            .BeSealed().And().HaveNameEndingWith("Controller")
            .GetResult());

    [Fact]
    public void Implementacoes_dos_services_ficam_escondidas_atras_das_interfaces() =>
        Validar(Types.InAssembly(AssemblyApplication).That().ResideInNamespaceStartingWith($"{Application}.Services")
            .And().AreClasses().Should().NotBePublic()
            .GetResult());

    [Fact]
    public void Repositorios_ficam_escondidos_atras_dos_contratos_do_Core() =>
        Validar(Types.InAssembly(AssemblyInfrastructure).That().HaveNameEndingWith("Repository")
            .Should().NotBePublic()
            .GetResult());
}

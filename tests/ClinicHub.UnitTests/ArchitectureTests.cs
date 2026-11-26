using System.Reflection;
using ClinicHub.Application;
using ClinicHub.Domain.Entities;
using Shouldly;
using Xunit;

namespace ClinicHub.UnitTests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Domain_ShouldNotDependOn_ApplicationInfrastructureOrFrameworks()
    {
        Assembly domainAssembly = typeof(User).Assembly;
        string[] forbiddenPrefixes =
        [
            "ClinicHub.Application",
            "ClinicHub.Infrastructure",
            "ClinicHub.Api",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore"
        ];

        string[] referenced = domainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        foreach (string prefix in forbiddenPrefixes)
        {
            referenced.ShouldNotContain(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Application_ShouldNotDependOn_InfrastructureOrApi()
    {
        Assembly applicationAssembly = typeof(DependencyInjection).Assembly;
        string[] forbiddenPrefixes =
        [
            "ClinicHub.Infrastructure",
            "ClinicHub.Api",
            "Microsoft.EntityFrameworkCore",
            "Npgsql"
        ];

        string[] referenced = applicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        foreach (string prefix in forbiddenPrefixes)
        {
            referenced.ShouldNotContain(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
    }
}

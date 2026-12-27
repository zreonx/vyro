using NetArchTest.Rules;
using Vyro.Modules.Channels;
using Vyro.Modules.Engagement;
using Vyro.Modules.Identity;
using Vyro.Modules.Moderation;
using Vyro.Modules.Uploads;
using Vyro.Modules.Videos;
using Xunit;

namespace Vyro.ArchitectureTests;

public sealed class ModuleBoundaryTests
{
    private static readonly (string Name, System.Reflection.Assembly Assembly, string InfraNamespace)[] Modules =
    [
        ("Identity", typeof(IdentityModule).Assembly, "Vyro.Modules.Identity.Infrastructure"),
        ("Channels", typeof(ChannelsModule).Assembly, "Vyro.Modules.Channels.Infrastructure"),
        ("Videos", typeof(VideosModule).Assembly, "Vyro.Modules.Videos.Infrastructure"),
        ("Uploads", typeof(UploadsModule).Assembly, "Vyro.Modules.Uploads.Infrastructure"),
        ("Engagement", typeof(EngagementModule).Assembly, "Vyro.Modules.Engagement.Infrastructure"),
        ("Moderation", typeof(ModerationModule).Assembly, "Vyro.Modules.Moderation.Infrastructure")
    ];

    [Fact]
    public void DomainTypes_ShouldNotDependOnEfCoreOrAspNetCore()
    {
        foreach (var (name, assembly, _) in Modules)
        {
            var result = Types.InAssembly(assembly)
                .That()
                .ResideInNamespaceContaining(".Domain")
                .ShouldNot()
                .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
                .GetResult();

            Assert.True(
                result.IsSuccessful,
                $"Domain purity violated in {name}: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }
    }

    [Fact]
    public void Modules_ShouldNotReferenceOtherModulesInfrastructure()
    {
        foreach (var (name, assembly, ownInfra) in Modules)
        {
            var forbidden = Modules
                .Where(m => m.InfraNamespace != ownInfra)
                .Select(m => m.InfraNamespace)
                .ToArray();

            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny(forbidden)
                .GetResult();

            Assert.True(
                result.IsSuccessful,
                $"Cross-module infra reference in {name}: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }
    }
}

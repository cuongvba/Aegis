using System.Collections.Generic;
using Aegis.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Aegis.UnitTests;

public class RuntimeProfileTwoWorldsTests
{
    [Fact]
    public void Resolve_NanoLiteMode_DisablesHeavyWorkersAndLimitsModules()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AEGIS_IMPACT_MODE"] = "lite"
            })
            .Build();

        var profile = AegisRuntimeProfile.Resolve(config);
        var snap = profile.ToSnapshot();

        Assert.Equal(AegisWorldProfile.NANO_LITE, profile.WorldProfile);
        Assert.True(snap.IsNanoLite);
        Assert.False(snap.EnableBackgroundWorkers);
        Assert.False(snap.EnableEnterpriseBilling);
        Assert.False(snap.EnableKeycloak);
        Assert.True(snap.EnableOfflineSync);
        Assert.Equal(768, snap.RecommendedMemoryBudgetMb);
        Assert.Contains("VISUAL_LAB", snap.EnabledModules);
        Assert.DoesNotContain("BILLING", snap.EnabledModules);
    }

    [Fact]
    public void Resolve_SovereignVaultMode_EnablesFullEnterpriseModulesAndStrictJwtWhenConfigured()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AEGIS_IMPACT_MODE"] = "sovereign",
                ["OmniWork:RequireStrictJwtAuth"] = "true"
            })
            .Build();

        var profile = AegisRuntimeProfile.Resolve(config);
        var snap = profile.ToSnapshot();

        Assert.Equal(AegisWorldProfile.SOVEREIGN_VAULT, profile.WorldProfile);
        Assert.False(snap.IsNanoLite);
        Assert.True(snap.StrictJwtAuth);
        Assert.True(snap.EnableBackgroundWorkers);
        Assert.True(snap.EnableEnterpriseBilling);
        Assert.True(snap.EnableKeycloak);
        Assert.Contains("OMNIWORK", snap.EnabledModules);
        Assert.Contains("ISMS", snap.EnabledModules);
    }

    [Fact]
    public void SanitizeForCommons_StripsTenantAndPiiFields()
    {
        var raw = new[]
        {
            new CommonsRawItem("Hàm số bậc 2", "TOAN_10", "Tìm đỉnh parabol", "A", "TENANT-VIP-99", "teacher@school.vn", "0901234567"),
            new CommonsRawItem("", "GENERAL", "", "", "TENANT-VIP-99", null, null)
        };

        var pack = AegisRuntimeProfile.SanitizeForCommons(raw);

        Assert.Equal(1, pack.ItemCount);
        Assert.Equal("GLOBAL_COMMONS_PII_STRIPPED", pack.Items[0].SanitizedScope);
        Assert.Equal("Hàm số bậc 2", pack.Items[0].Title);
    }
}

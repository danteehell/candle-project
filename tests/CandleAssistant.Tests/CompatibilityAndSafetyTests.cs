using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Models;
using CandleAssistant.Core.Services;

namespace CandleAssistant.Tests;

public sealed class CompatibilityAndSafetyTests
{
    [Fact]
    public void SoyAndBeeswax_ReferenceExampleStillRequiresTesting()
    {
        var report = new WaxCompatibilityChecker().Check([
            new WaxComponent { Type = WaxType.Soy, MassGrams = 80 },
            new WaxComponent { Type = WaxType.Beeswax, MassGrams = 20 }
        ]);

        Assert.Equal(CompatibilityStatus.RequiresTesting, report.OverallStatus);
        Assert.Contains(report.Findings, x => x.SourceUrl is not null && x.Message.Contains("не подтверждает", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void UnknownCombination_IsNotAutomaticallyApproved()
    {
        var report = new WaxCompatibilityChecker().Check([
            new WaxComponent { Type = WaxType.Coconut, MassGrams = 70 },
            new WaxComponent { Type = WaxType.Beeswax, MassGrams = 30 }
        ]);

        Assert.NotEqual(CompatibilityStatus.NotRecommended, report.OverallStatus);
        Assert.Contains(report.Findings, x => x.Status == CompatibilityStatus.NoData);
    }

    [Fact]
    public void AromaOil_IsNotAutomaticallyMarkedCompatible()
    {
        var recipe = new CandleRecipe
        {
            WaxComponents = [new WaxComponent { Type = WaxType.Soy, MassGrams = 100 }],
            AromaticAdditives = new AromaticAdditiveSelection { AromaOilAdded = true }
        };

        var report = new WaxCompatibilityChecker().Check(recipe);
        Assert.Equal(CompatibilityStatus.NoData, report.OverallStatus);
        Assert.Contains(report.Findings, x => x.Title == "Аромамасло" && x.Status == CompatibilityStatus.NoData);
    }

    [Fact]
    public void DriedFlowers_CreateCriticalWarning()
    {
        var recipe = new CandleRecipe
        {
            Decorations = [new DecorationSelection { Type = DecorationType.DriedFlowers, IsSelected = true }]
        };

        var warnings = new SafetyAnalyzer().Analyze(recipe);
        Assert.Contains(warnings, x => x.IsCritical && x.Title == "Сухоцветы");
    }
}

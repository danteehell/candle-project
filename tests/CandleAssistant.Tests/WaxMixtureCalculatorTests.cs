using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Models;
using CandleAssistant.Core.Services;

namespace CandleAssistant.Tests;

public sealed class WaxMixtureCalculatorTests
{
    [Fact]
    public void Calculate_ReturnsTotalMassAndPercentages()
    {
        var calculator = new WaxMixtureCalculator();
        var result = calculator.Calculate([
            new WaxComponent { Type = WaxType.Soy, MassGrams = 180 },
            new WaxComponent { Type = WaxType.Beeswax, MassGrams = 20 }
        ]);

        Assert.Equal(200m, result.TotalMassGrams);
        Assert.Contains(result.Shares, x => x.Type == WaxType.Soy && x.Percentage == 90m);
        Assert.Contains(result.Shares, x => x.Type == WaxType.Beeswax && x.Percentage == 10m);
    }

    [Fact]
    public void AddingBeeswax_ShiftsApproximateColorTowardYellow()
    {
        var calculator = new WaxMixtureCalculator();
        var soyOnly = calculator.Calculate([new WaxComponent { Type = WaxType.Soy, MassGrams = 100 }]);
        var blended = calculator.Calculate([
            new WaxComponent { Type = WaxType.Soy, MassGrams = 80 },
            new WaxComponent { Type = WaxType.Beeswax, MassGrams = 20 }
        ]);

        Assert.NotEqual(soyOnly.ApproximateColorHex, blended.ApproximateColorHex);
    }

    [Fact]
    public void EmptyComposition_ReturnsZeroAndDefaultColor()
    {
        var result = new WaxMixtureCalculator().Calculate([]);
        Assert.Equal(0m, result.TotalMassGrams);
        Assert.Equal("#F4EFE2", result.ApproximateColorHex);
    }
}

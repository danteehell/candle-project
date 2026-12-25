using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Models;

namespace CandleAssistant.Core.Services;
// Расчёт массы восков, процентов и цвета смеси
/// <summary>
/// Calculates mass shares and an illustrative colour. The colour is not a laboratory prediction.
/// </summary>
public sealed class WaxMixtureCalculator
{
    private static readonly IReadOnlyDictionary<WaxType, (int R, int G, int B)> WaxColors =
        new Dictionary<WaxType, (int R, int G, int B)>
        {
            [WaxType.Soy] = (244, 239, 226),
            [WaxType.Coconut] = (250, 246, 235),
            [WaxType.SoyCoconut] = (241, 235, 219),
            [WaxType.Beeswax] = (218, 179, 75),
            [WaxType.Gel] = (218, 235, 231),
            [WaxType.Paraffin] = (245, 242, 233)
        };

    public WaxMixtureSummary Calculate(IEnumerable<WaxComponent> components)
    {
        ArgumentNullException.ThrowIfNull(components);
        var valid = components.Where(x => x.MassGrams > 0).ToList();
        var total = valid.Sum(x => x.MassGrams);

        if (total <= 0)
        {
            return new WaxMixtureSummary(0, [], "#F4EFE2");
        }

        var shares = valid
            .GroupBy(x => x.Type)
            .Select(group => new WaxShare(
                group.Key,
                group.Sum(x => x.MassGrams),
                decimal.Round(group.Sum(x => x.MassGrams) / total * 100m, 2)))
            .OrderBy(x => x.Type)
            .ToList();

        return new WaxMixtureSummary(total, shares, BlendColor(shares));
    }

    // считает цвет 
    private static string BlendColor(IReadOnlyCollection<WaxShare> shares)
    {
        if (shares.Count == 0)
            return "#F4EFE2";

        double r = 0, g = 0, b = 0;
        foreach (var share in shares)
        {
            var color = WaxColors[share.Type];
            var weight = (double)(share.Percentage / 100m);
            r += ToLinear(color.R / 255d) * weight;
            g += ToLinear(color.G / 255d) * weight;
            b += ToLinear(color.B / 255d) * weight;
        }

        return $"#{ToByte(ToSrgb(r)):X2}{ToByte(ToSrgb(g)):X2}{ToByte(ToSrgb(b)):X2}";
    }

    private static double ToLinear(double value) => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    private static double ToSrgb(double value) => value <= 0.0031308 ? value * 12.92 : 1.055 * Math.Pow(value, 1 / 2.4) - 0.055;
    private static int ToByte(double value) => (int)Math.Clamp(Math.Round(value * 255), 0, 255);
}

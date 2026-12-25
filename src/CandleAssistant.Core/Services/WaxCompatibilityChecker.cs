using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Interfaces;
using CandleAssistant.Core.Models;

namespace CandleAssistant.Core.Services;
// Проверка совместимости восков и ароматических добавок
/// <summary>
/// Conservative starter rules. Unknown combinations are never treated as approved.
/// The 80/20 soy/beeswax note is a published example for a specific soy wax product, not a universal rule.
/// </summary>
public sealed class WaxCompatibilityChecker : ICompatibilityChecker
{
    private const string SoyBeeswaxExampleUrl = "https://www.candlescience.com/learning/diy-citronella-candles/";
    public CompatibilityReport Check(CandleRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var waxReport = Check(recipe.WaxComponents);
        var findings = waxReport.Findings.ToList();

        if (recipe.AromaticAdditives.CandleFragranceAdded)
        {
            findings.Add(new CompatibilityFinding(
                "Готовая аромаотдушка",
                CompatibilityStatus.NoData,
                "По одной категории нельзя проверить конкретную аромаотдушку. Убедитесь, что конкретный продукт предназначен для свечей; его совместимость с выбранной восковой смесью требует отдельного подтверждения."));
        }

        if (recipe.AromaticAdditives.AromaOilAdded)
        {
            findings.Add(new CompatibilityFinding(
                "Аромамасло",
                CompatibilityStatus.NoData,
                "Категория «аромамасло» слишком широкая для автоматического разрешения. Некоторые продукты могут не предназначаться для свечей или быть несовместимыми с отдельными восковыми системами. Без данных о конкретном продукте приложение не подтверждает совместимость."));
        }

        if (recipe.WaxComponents.Any(x => x.Type == WaxType.Gel) &&
            (recipe.AromaticAdditives.CandleFragranceAdded || recipe.AromaticAdditives.AromaOilAdded))
        {
            findings.Add(new CompatibilityFinding(
                "Ароматическая добавка в гелевом воске",
                CompatibilityStatus.RequiresTesting,
                "Для гелевых систем особенно важно использовать добавки, предназначенные для конкретного типа геля. Не переносите рекомендации для обычных восков на гелевые свечи."));
        }

        var overall = findings.Any(x => x.Status == CompatibilityStatus.RequiresTesting)
            ? CompatibilityStatus.RequiresTesting
            : findings.Any(x => x.Status == CompatibilityStatus.NoData)
                ? CompatibilityStatus.NoData
                : waxReport.OverallStatus;

        var summary = overall switch
        {
            CompatibilityStatus.RequiresTesting => "Нужны дополнительные испытания. Найденные примеры не являются универсальным разрешением.",
            CompatibilityStatus.NoData when recipe.AromaticAdditives.CandleFragranceAdded || recipe.AromaticAdditives.AromaOilAdded => "Недостаточно данных для подтверждения совместимости ароматической добавки с выбранным воском.",
            _ => waxReport.Summary
        };

        return new CompatibilityReport(overall, summary, findings);
    }

    public CompatibilityReport Check(IEnumerable<WaxComponent> components)
    {
        ArgumentNullException.ThrowIfNull(components);
        var valid = components.Where(x => x.MassGrams > 0).ToList();
        var grouped = valid.GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key, Mass = g.Sum(x => x.MassGrams) })
            .ToList();

        if (grouped.Count <= 1)
        {
            return new CompatibilityReport(
                CompatibilityStatus.NoData,
                grouped.Count == 0 ? "Добавьте воск, чтобы проверить состав." : "Используется один вид воска: проверка смешивания не требуется.",
                []);
        }

        var total = grouped.Sum(x => x.Mass);
        var shares = grouped.ToDictionary(x => x.Type, x => x.Mass / total * 100m);
        var findings = new List<CompatibilityFinding>();

        if (grouped.Any(x => x.Type == WaxType.Gel))
        {
            findings.Add(new CompatibilityFinding(
                "Гелевый воск в смеси",
                CompatibilityStatus.RequiresTesting,
                "Гелевый воск — отдельная система. Не переносите на него правила обычных восковых смесей. Используйте смешивание только при наличии прямого подтверждения для конкретных материалов и технологии."));
        }

        var types = grouped.Select(x => x.Type).ToHashSet();
        if (types.Contains(WaxType.Soy) && types.Contains(WaxType.Beeswax))
        {
            var soy = shares[WaxType.Soy];
            var bees = shares[WaxType.Beeswax];
            var matchesPublishedExample = types.Count == 2 && Math.Abs(soy - 80m) < 0.01m && Math.Abs(bees - 20m) < 0.01m;
            var message = matchesPublishedExample
                ? "Найден опубликованный практический пример 80/20: Golden Brands 444 (соевый воск) и жёлтый пчелиный воск. Это не подтверждает любую другую соевую основу и не заменяет тестирование вашей свечи."
                : "Для соевого и пчелиного воска опубликован пример 80/20 на конкретной соевой основе. Ваша доля отличается либо в смеси есть другие воски; пример нельзя считать подтверждением этой рецептуры. Нужны отдельные испытания.";

            findings.Add(new CompatibilityFinding(
                "Соевый + пчелиный",
                CompatibilityStatus.RequiresTesting,
                message,
                SoyBeeswaxExampleUrl));
        }

        if (types.Contains(WaxType.Soy) && types.Contains(WaxType.Coconut))
        {
            findings.Add(new CompatibilityFinding(
                "Соевый + кокосовый",
                CompatibilityStatus.RequiresTesting,
                "Существуют готовые соево-кокосовые продукты. Это не доказывает, что любые самостоятельно выбранные соевый и кокосовый воски дадут те же свойства. Для вашей смеси нужны отдельные испытания."));
        }

        if (types.Contains(WaxType.Soy) && types.Contains(WaxType.Paraffin))
        {
            findings.Add(new CompatibilityFinding(
                "Соевый + парафин",
                CompatibilityStatus.RequiresTesting,
                "Существуют готовые промышленные парафино-соевые смеси. Их состав и свойства нельзя автоматически переносить на самостоятельно приготовленную смесь."));
        }

        if (types.Contains(WaxType.Coconut) && types.Contains(WaxType.Paraffin))
        {
            findings.Add(new CompatibilityFinding(
                "Кокосовый + парафин",
                CompatibilityStatus.RequiresTesting,
                "Существуют готовые промышленные кокосово-парафиновые смеси. Для самостоятельно смешанных материалов требуется отдельная проверка."));
        }

        var knownPairs = findings.Count;
        var allPairsCount = grouped.Count * (grouped.Count - 1) / 2;
        if (knownPairs < allPairsCount || grouped.Count > 2)
        {
            findings.Add(new CompatibilityFinding(
                "Полный состав смеси",
                CompatibilityStatus.NoData,
                "Для части сочетаний нет подтверждённых данных. Если компонентов больше двух, оцените всю смесь целиком: наличие отдельных известных пар не подтверждает безопасность общей рецептуры."));
        }

        if (findings.Count == 0)
        {
            findings.Add(new CompatibilityFinding(
                "Сочетание восков",
                CompatibilityStatus.NoData,
                "В базе нет подтверждённых данных для выбранного сочетания. Приложение не будет автоматически считать его допустимым."));
        }

        var overall = findings.Any(x => x.Status == CompatibilityStatus.RequiresTesting)
            ? CompatibilityStatus.RequiresTesting
            : CompatibilityStatus.NoData;

        var summary = overall == CompatibilityStatus.RequiresTesting
            ? "Нужны дополнительные испытания. Найденные примеры не являются универсальным разрешением."
            : "Недостаточно данных, чтобы оценить выбранную смесь.";

        return new CompatibilityReport(overall, summary, findings);
    }
}

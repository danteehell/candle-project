using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Interfaces;
using CandleAssistant.Core.Models;

namespace CandleAssistant.Core.Services;
// 	Выявление потенциальных опасностей свечи
public sealed class SafetyAnalyzer : ISafetyAnalyzer
{
    public IReadOnlyList<SafetyWarning> Analyze(CandleRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var warnings = new List<SafetyWarning>();

        foreach (var decoration in recipe.Decorations.Where(x => x.IsSelected))
        {
            var warning = decoration.Type switch
            {
                DecorationType.DriedFlowers => new SafetyWarning("Сухоцветы", "Сухоцветы горючи. Не размещайте их в зоне пламени и расплавленного воска: они могут воспламениться.", true),
                DecorationType.Cinnamon => new SafetyWarning("Корица", "Палочка корицы и молотая корица — горючие материалы. Не размещайте их в зоне горения.", true),
                DecorationType.DriedCitrus => new SafetyWarning("Сушёные цитрусы", "Сушёные цитрусы могут воспламениться. Не размещайте их рядом с фитилём и в зоне расплавленного воска.", true),
                DecorationType.CoffeeBeans => new SafetyWarning("Кофейные зёрна", "Кофейные зёрна — горючий декор. Не размещайте их в зоне горения.", true),
                DecorationType.WaxDecor => new SafetyWarning("Восковой декор", "Восковые элементы могут менять характер горения. Проведите тестирование готовой свечи."),
                _ => new SafetyWarning("Другой декор", "Оцените горючесть, термостойкость и поведение декоративного элемента при нагреве до его использования.", true)
            };
            warnings.Add(warning);
        }

        if (recipe.AromaticAdditives.AromaOilAdded)
        {
            warnings.Add(new SafetyWarning(
                "Аромамасло",
                "Само название «аромамасло» не подтверждает пригодность для свечей. Убедитесь, что конкретный продукт предназначен для такого применения и подходит выбранной восковой основе."));
        }

        if (recipe.AromaticAdditives.CandleFragranceAdded)
        {
            warnings.Add(new SafetyWarning(
                "Аромаотдушка",
                "Убедитесь, что выбранная аромаотдушка предназначена для свечей. Совместимость конкретного состава с восковой смесью нельзя определить только по названию категории."));
        }

        if (recipe.Wick.Count > 1)
        {
            warnings.Add(new SafetyWarning(
                "Несколько фитилей",
                "Универсального расстояния между фитилями нет. Учитывайте геометрию свечи и проверяйте горение всей конструкции, включая нагрев ёмкости."));
        }

        if (recipe.Wick.Type == WickType.Wooden)
        {
            warnings.Add(new SafetyWarning(
                "Деревянный фитиль",
                "Подберите держатель под конкретную ширину и толщину деревянного фитиля. Факт, что фитиль изготовлен из определённой породы дерева, сам по себе не подтверждает качество горения."));
        }

        if (recipe.Wick.Type == WickType.Cotton)
        {
            warnings.Add(new SafetyWarning(
                "Хлопковый фитиль",
                "Проверьте соответствие металлического держателя конкретному фитилю и надёжность фиксации на дне ёмкости."));
        }

        if (recipe.WaxComponents.Select(x => x.Type).Distinct().Count() > 1)
        {
            warnings.Add(new SafetyWarning(
                "Изменён состав воска",
                "Изменение типа или доли воска меняет рецептуру. После изменения состава заново проверьте фитиль и проведите испытания готовой свечи."));
        }

        return warnings;
    }
}

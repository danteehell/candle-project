using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Models;
using CandleAssistant.Core.Services;

namespace CandleAssistant.WPF.Views;

public partial class RecipeDetailsPage : Page
{
    private readonly CandleRecipe _recipe;

    public event Action? BackRequested;
    public event Action<CandleRecipe>? EditRequested;

    public RecipeDetailsPage(CandleRecipe recipe)
    {
        InitializeComponent();

        _recipe = recipe.Copy();
        DataContext = new RecipeDetailsPageViewModel(_recipe);
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        BackRequested?.Invoke();
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        EditRequested?.Invoke(_recipe.Copy());
    }
}

public sealed class RecipeDetailsPageViewModel
{
    public string Name { get; }
    public string CreatedAtText { get; }

    public string TotalWaxMass { get; }
    public string WaxCompositionText { get; }
    public Brush WaxBrush { get; }

    public double WickWidth { get; }
    public Brush WickBrush { get; }
    public string WickSummary { get; }
    public string WickSizeText { get; }
    public string WickCountText { get; }
    public string WickHolderText { get; }

    public string ContainerName { get; }
    public string ContainerGuidance { get; }

    public string AromaticAdditivesText { get; }
    public string DecorationsText { get; }

    public string CompatibilitySummary { get; }
    public string CompatibilityDetails { get; }
    public string CompatibilitySourceUrl { get; }

    public string SafetySummary { get; }

    public ObservableCollection<WaxDetailItem> WaxItems { get; }
    public ObservableCollection<SafetyWarning> SafetyWarnings { get; }

    public RecipeDetailsPageViewModel(CandleRecipe recipe)
    {
        Name = string.IsNullOrWhiteSpace(recipe.Name)
            ? "Без названия"
            : recipe.Name;

        CreatedAtText = $"Создано: {recipe.CreatedAt:dd.MM.yyyy HH:mm}";

        var total = recipe.WaxComponents.Sum(x => x.MassGrams);

        TotalWaxMass = $"Общая масса: {total:0.##} г";

        WaxItems = new ObservableCollection<WaxDetailItem>(
            recipe.WaxComponents.Select(x =>
            {
                var percentage = total > 0
                    ? x.MassGrams / total * 100m
                    : 0m;

                return new WaxDetailItem(
                    WaxName(x.Type),
                    $"{x.MassGrams:0.##} г",
                    $"{percentage:0.##}%"
                );
            })
        );

        WaxCompositionText = string.Join(
            " · ",
            WaxItems.Select(x => $"{x.Name} {x.PercentageText}")
        );

        var mixture = new WaxMixtureCalculator().Calculate(recipe.WaxComponents);
        var brushConverter = new BrushConverter();

        WaxBrush = brushConverter.ConvertFromString(
            mixture.ApproximateColorHex
        ) as Brush ?? Brushes.Ivory;

        WickWidth = recipe.Wick.Type == WickType.Cotton ? 3 : 8;

        WickBrush = recipe.Wick.Type == WickType.Cotton
            ? Brushes.White
            : new SolidColorBrush(Color.FromRgb(126, 78, 45));

        WickSummary = recipe.Wick.Type switch
        {
            WickType.Cotton => "Хлопковый · белый",
            WickType.Wooden => $"Деревянный · {WoodName(recipe.Wick.WoodSpecies)}",
            _ => "Неизвестный тип"
        };

        WickSizeText = $"Размер / серия: {recipe.Wick.Size}";
        WickCountText = $"Количество фитилей: {recipe.Wick.Count}";

        WickHolderText =
            $"{HolderName(recipe.Wick.HolderType)}. " +
            (recipe.Wick.HasAdhesiveSticker
                ? "Стикер для фиксации предусмотрен."
                : "Стикер для фиксации не указан.");

        ContainerName = ContainerNameOf(recipe.Container.Type);

        ContainerGuidance = new ContainerGuidanceService()
            .GetGuidance(recipe.Container.Type);

        var additives = new System.Collections.Generic.List<string>();

        if (recipe.AromaticAdditives.CandleFragranceAdded)
            additives.Add("Готовая аромаотдушка");

        if (recipe.AromaticAdditives.AromaOilAdded)
            additives.Add("Аромамасло");

        AromaticAdditivesText = additives.Count == 0
            ? "Не добавлены"
            : string.Join(", ", additives);

        var decorations = recipe.Decorations
            .Where(x => x.IsSelected)
            .Select(x => DecorationName(x.Type))
            .ToList();

        DecorationsText = decorations.Count == 0
            ? "Не выбраны"
            : string.Join(", ", decorations);

        var compatibility = new WaxCompatibilityChecker().Check(recipe);

        CompatibilitySummary = compatibility.Summary;

        CompatibilityDetails = compatibility.Findings.Count == 0
            ? "Отдельные замечания не сформированы."
            : string.Join(
                Environment.NewLine + Environment.NewLine,
                compatibility.Findings.Select(x => $"{x.Title}: {x.Message}")
            );

        CompatibilitySourceUrl =
            compatibility.Findings.FirstOrDefault(x =>
                !string.IsNullOrWhiteSpace(x.SourceUrl))?.SourceUrl
            ?? string.Empty;

        var warnings = new SafetyAnalyzer().Analyze(recipe).ToList();

        SafetyWarnings = new ObservableCollection<SafetyWarning>(warnings);

        SafetySummary = warnings.Count == 0
            ? "Автоматический анализ не сформировал предупреждений. Это не является подтверждением безопасности свечи."
            : $"Найдено предупреждений: {warnings.Count}.";
    }

    private static string WaxName(WaxType type) => type switch
    {
        WaxType.Soy => "Соевый",
        WaxType.Coconut => "Кокосовый",
        WaxType.SoyCoconut => "Соево-кокосовый",
        WaxType.Beeswax => "Пчелиный",
        WaxType.Gel => "Гелевый",
        WaxType.Paraffin => "Парафин",
        _ => type.ToString()
    };

    private static string WoodName(WoodSpecies species) => species switch
    {
        WoodSpecies.Beech => "бук",
        WoodSpecies.Cherry => "вишня",
        WoodSpecies.Other => "другая порода",
        _ => species.ToString()
    };

    private static string HolderName(WickHolderType type) => type switch
    {
        WickHolderType.MetalSustainer => "Металлический держатель-сустейнер",
        WickHolderType.WoodenWickClip => "Держатель-клипса для деревянного фитиля",
        _ => type.ToString()
    };

    private static string ContainerNameOf(ContainerType type) => type switch
    {
        ContainerType.Glass => "Стеклянная",
        ContainerType.Ceramic => "Керамическая",
        ContainerType.Metal => "Металлическая",
        ContainerType.Wood => "Деревянная",
        ContainerType.CoconutShell => "Кокосовая скорлупа",
        _ => type.ToString()
    };

    private static string DecorationName(DecorationType type) => type switch
    {
        DecorationType.DriedFlowers => "Сухоцветы",
        DecorationType.Cinnamon => "Палочка корицы",
        DecorationType.DriedCitrus => "Сушёные цитрусы",
        DecorationType.CoffeeBeans => "Кофейные зёрна",
        DecorationType.WaxDecor => "Восковой декор",
        _ => type.ToString()
    };
}

public sealed record WaxDetailItem(
    string Name,
    string MassText,
    string PercentageText
);
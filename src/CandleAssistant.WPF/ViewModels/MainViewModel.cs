using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using CandleAssistant.WPF.Views;
using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Models;
using CandleAssistant.Core.Services;
using CandleAssistant.Infrastructure.Persistence;

namespace CandleAssistant.WPF.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    public event Action<CandleRecipe>? RecipeDetailsRequested;
    private readonly WaxMixtureCalculator _calculator = new();
    private readonly WaxCompatibilityChecker _compatibilityChecker = new();
    private readonly SafetyAnalyzer _safetyAnalyzer = new();
    private readonly ContainerGuidanceService _containerGuidanceService = new();
    private readonly JsonStateStorage _storage = new();
    private ApplicationState _state = new();
    private string _recipeName = "Моя свеча";
    private WickType _selectedWickType = WickType.Cotton;
    private WoodSpecies _selectedWoodSpecies = WoodSpecies.Beech;
    private ContainerType _selectedContainer = ContainerType.Glass;
    private int _wickCount = 1;
    private string _wickSize = "Не выбран";
    private bool _candleFragranceAdded;
    private bool _aromaOilAdded;
    private bool _driedFlowers;
    private bool _cinnamon;
    private bool _driedCitrus;
    private bool _coffeeBeans;
    private bool _waxDecor;
    private string _userMode = "Начинающий";
    private string _statusMessage = "Добавьте компоненты и соберите свою свечу.";
    private string _compatibilitySummary = "Добавьте воск, чтобы проверить состав.";
    private string _compatibilityDetails = "Совместимость будет обновляться при изменении состава.";
    private string? _compatibilitySourceUrl;
    private string _containerGuidance = string.Empty;
    private string _holderGuidance = string.Empty;
    private Brush _previewBrush = new SolidColorBrush(Color.FromRgb(244, 239, 226));
    private Brush _containerBrush = new SolidColorBrush(Color.FromArgb(35, 155, 176, 195));
    private Brush _containerBorderBrush = new SolidColorBrush(Color.FromRgb(159, 178, 191));

    public MainViewModel()
    {
        WaxComponents = new ObservableCollection<WaxComponentViewModel>();
        PreviewWicks = new ObservableCollection<PreviewWickViewModel>();
        DecorationPreviews = new ObservableCollection<DecorationPreviewViewModel>();
        SafetyWarnings = new ObservableCollection<SafetyWarning>();
        SavedRecipes = new ObservableCollection<RecipeListItemViewModel>();

        AddWaxCommand = new RelayCommand(AddWax);
        RemoveWaxCommand = new RelayCommand(RemoveWax);
        NewRecipeCommand = new RelayCommand(_ => NewRecipe());
        SaveRecipeCommand = new RelayCommand(_ => SaveRecipe());
        SaveStateCommand = new RelayCommand(async _ => await SaveStateAsync());
        LoadStateCommand = new RelayCommand(async _ => await LoadStateAsync());
        LoadRecipeCommand = new RelayCommand(LoadRecipe);
        OpenRecipeDetailsCommand = new RelayCommand(OpenRecipeDetails);
        DeleteRecipeCommand = new RelayCommand(DeleteRecipe);
        HelpCommand = new RelayCommand(_ => ShowHelp());
        ResetCommand = new RelayCommand(_ => NewRecipe());
        AddWickCommand = new RelayCommand(_ => WickCount = Math.Min(5, WickCount + 1));
        RemoveWickCommand = new RelayCommand(_ => WickCount = Math.Max(1, WickCount - 1));

        WaxComponents.CollectionChanged += (_, _) => RefreshAnalysis();
        AddInitialWax();
        RefreshWicks();
        RefreshAnalysis();
        RefreshRecipes();
    }

    public ObservableCollection<WaxComponentViewModel> WaxComponents { get; }
    public ObservableCollection<PreviewWickViewModel> PreviewWicks { get; }
    public ObservableCollection<DecorationPreviewViewModel> DecorationPreviews { get; }
    public ObservableCollection<SafetyWarning> SafetyWarnings { get; }
    public ObservableCollection<RecipeListItemViewModel> SavedRecipes { get; }

    public RelayCommand AddWaxCommand { get; }
    public RelayCommand RemoveWaxCommand { get; }
    public RelayCommand NewRecipeCommand { get; }
    public RelayCommand SaveRecipeCommand { get; }
    public RelayCommand SaveStateCommand { get; }
    public RelayCommand LoadStateCommand { get; }
    public RelayCommand LoadRecipeCommand { get; }
    public RelayCommand OpenRecipeDetailsCommand { get; }
    public RelayCommand DeleteRecipeCommand { get; }
    public RelayCommand HelpCommand { get; }
    public RelayCommand ResetCommand { get; }
    public RelayCommand AddWickCommand { get; }
    public RelayCommand RemoveWickCommand { get; }

    public string RecipeName
    {
        get => _recipeName;
        set { if (SetProperty(ref _recipeName, value)) UpdateCurrentRecipeName(); }
    }

    public WickType SelectedWickType
    {
        get => _selectedWickType;
        set
        {
            if (SetProperty(ref _selectedWickType, value))
            {
                OnPropertyChanged(nameof(WickTypeLabel));
                UpdateHolderGuidance();
                RefreshWicks();
                RefreshAnalysis();
            }
        }
    }

    public WoodSpecies SelectedWoodSpecies
    {
        get => _selectedWoodSpecies;
        set { if (SetProperty(ref _selectedWoodSpecies, value)) { OnPropertyChanged(nameof(WoodSpeciesLabel)); RefreshAnalysis(); } }
    }

    public ContainerType SelectedContainer
    {
        get => _selectedContainer;
        set
        {
            if (SetProperty(ref _selectedContainer, value))
            {
                OnPropertyChanged(nameof(ContainerLabel));
                UpdateContainerAppearance();
                ContainerGuidance = _containerGuidanceService.GetGuidance(value);
            }
        }
    }

    public int WickCount
    {
        get => _wickCount;
        set
        {
            if (SetProperty(ref _wickCount, Math.Clamp(value, 1, 5)))
            {
                RefreshWicks();
                RefreshAnalysis();
            }
        }
    }

    public string WickSize
    {
        get => _wickSize;
        set { if (SetProperty(ref _wickSize, value)) RefreshAnalysis(); }
    }

    public bool CandleFragranceAdded
    {
        get => _candleFragranceAdded;
        set { if (SetProperty(ref _candleFragranceAdded, value)) RefreshAnalysis(); }
    }

    public bool AromaOilAdded
    {
        get => _aromaOilAdded;
        set { if (SetProperty(ref _aromaOilAdded, value)) RefreshAnalysis(); }
    }

    public bool DriedFlowers { get => _driedFlowers; set { if (SetProperty(ref _driedFlowers, value)) RefreshAnalysis(); } }
    public bool Cinnamon { get => _cinnamon; set { if (SetProperty(ref _cinnamon, value)) RefreshAnalysis(); } }
    public bool DriedCitrus { get => _driedCitrus; set { if (SetProperty(ref _driedCitrus, value)) RefreshAnalysis(); } }
    public bool CoffeeBeans { get => _coffeeBeans; set { if (SetProperty(ref _coffeeBeans, value)) RefreshAnalysis(); } }
    public bool WaxDecor { get => _waxDecor; set { if (SetProperty(ref _waxDecor, value)) RefreshAnalysis(); } }

    public string UserMode
    {
        get => _userMode;
        set
        {
            if (SetProperty(ref _userMode, value))
            {
                _state.Settings.UserMode = value;
                OnPropertyChanged(nameof(ModeHintText));
            }
        }
    }

    public IReadOnlyList<string> UserModes { get; } = ["Начинающий", "Профессиональный"];
    public string ModeHintText => UserMode == "Начинающий"
        ? "Подробные объяснения и обучающие подсказки. Предупреждения о безопасности всегда остаются видимыми."
        : "Компактное представление технических результатов. Предупреждения о безопасности всегда остаются видимыми.";

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string CompatibilitySummary { get => _compatibilitySummary; private set => SetProperty(ref _compatibilitySummary, value); }
    public string CompatibilityDetails { get => _compatibilityDetails; private set => SetProperty(ref _compatibilityDetails, value); }
    public string? CompatibilitySourceUrl { get => _compatibilitySourceUrl; private set => SetProperty(ref _compatibilitySourceUrl, value); }
    public string ContainerGuidance { get => _containerGuidance; private set => SetProperty(ref _containerGuidance, value); }
    public string HolderGuidance { get => _holderGuidance; private set => SetProperty(ref _holderGuidance, value); }
    public Brush PreviewBrush { get => _previewBrush; private set => SetProperty(ref _previewBrush, value); }
    public Brush ContainerBrush { get => _containerBrush; private set => SetProperty(ref _containerBrush, value); }
    public Brush ContainerBorderBrush { get => _containerBorderBrush; private set => SetProperty(ref _containerBorderBrush, value); }

    public string TotalWaxMass => $"{_calculator.Calculate(ToRecipe().WaxComponents).TotalMassGrams:0.##} г";
    public string WaxCompositionText
    {
        get
        {
            var summary = _calculator.Calculate(ToRecipe().WaxComponents);
            return summary.Shares.Count == 0 ? "Состав не задан" : string.Join(" · ", summary.Shares.Select(x => $"{WaxName(x.Type)} {x.Percentage:0.#}%"));
        }
    }
    public string WickTypeLabel => SelectedWickType == WickType.Cotton ? "Хлопковый · белый" : "Деревянный · коричневый";
    public string WoodSpeciesLabel => SelectedWoodSpecies switch { WoodSpecies.Beech => "Бук", WoodSpecies.Cherry => "Вишня", _ => "Другая порода" };
    public string ContainerLabel => SelectedContainer switch
    {
        ContainerType.Glass => "Стекло", ContainerType.Ceramic => "Керамика", ContainerType.Metal => "Металл",
        ContainerType.Wood => "Дерево", ContainerType.CoconutShell => "Кокосовая скорлупа", _ => SelectedContainer.ToString()
    };
    public bool IsWoodenWick => SelectedWickType == WickType.Wooden;
    public bool HasSafetyWarnings => SafetyWarnings.Count > 0;

    private void AddInitialWax()
    {
        WaxComponents.Add(new WaxComponentViewModel(WaxType.Soy, 180, RefreshAnalysis));
    }

    private void AddWax(object? parameter)
    {
        if (parameter is not WaxType waxType)
            return;

        var existing = WaxComponents.FirstOrDefault(x => x.Type == waxType);
        if (existing is not null)
            existing.MassGrams += 10;
        else
            WaxComponents.Add(new WaxComponentViewModel(waxType, 20, RefreshAnalysis));
        StatusMessage = $"Добавлен компонент: {WaxName(waxType)}.";
        RefreshAnalysis();
    }

    private void RemoveWax(object? parameter)
    {
        if (parameter is WaxComponentViewModel component)
        {
            WaxComponents.Remove(component);
            StatusMessage = $"Удалён компонент: {component.Name}.";
            RefreshAnalysis();
        }
    }

    private void RefreshAnalysis()
    {
        if (WaxComponents is null)
            return;

        var recipe = ToRecipe();
        var mixture = _calculator.Calculate(recipe.WaxComponents);
        PreviewBrush = BrushFromHex(mixture.ApproximateColorHex);
        foreach (var component in WaxComponents)
            component.UpdatePercentage(mixture.TotalMassGrams);

        OnPropertyChanged(nameof(TotalWaxMass));
        OnPropertyChanged(nameof(WaxCompositionText));

        var report = _compatibilityChecker.Check(recipe);
        CompatibilitySummary = report.Summary;
        CompatibilityDetails = string.Join(Environment.NewLine + Environment.NewLine,
            report.Findings.Select(x => $"• {x.Title}: {x.Message}"));
        CompatibilitySourceUrl = report.Findings.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.SourceUrl))?.SourceUrl;

        SafetyWarnings.Clear();
        foreach (var warning in _safetyAnalyzer.Analyze(recipe))
            SafetyWarnings.Add(warning);
        OnPropertyChanged(nameof(HasSafetyWarnings));

        RefreshDecorationPreviews();
        UpdateHolderGuidance();
        UpdateContainerAppearance();
    }

    private void RefreshWicks()
    {
        PreviewWicks.Clear();
        for (var i = 0; i < WickCount; i++)
            PreviewWicks.Add(new PreviewWickViewModel(SelectedWickType));
        OnPropertyChanged(nameof(IsWoodenWick));
    }

    private void RefreshDecorationPreviews()
    {
        DecorationPreviews.Clear();
        if (DriedFlowers) DecorationPreviews.Add(new DecorationPreviewViewModel("✿", "Сухоцветы"));
        if (Cinnamon) DecorationPreviews.Add(new DecorationPreviewViewModel("▰", "Корица"));
        if (DriedCitrus) DecorationPreviews.Add(new DecorationPreviewViewModel("◉", "Цитрус"));
        if (CoffeeBeans) DecorationPreviews.Add(new DecorationPreviewViewModel("●", "Кофе"));
        if (WaxDecor) DecorationPreviews.Add(new DecorationPreviewViewModel("✧", "Восковой декор"));
    }

    private void UpdateHolderGuidance()
    {
        HolderGuidance = SelectedWickType == WickType.Cotton
            ? "Для хлопкового фитиля: подходящий металлический держатель-сустейнер и стикер для фиксации на дне."
            : "Для деревянного фитиля: держатель/клипса под его ширину и толщину, а также подходящий стикер для фиксации.";
    }

    private void UpdateContainerAppearance()
    {
        (int r, int g, int b, int a, int br, int bg, int bb) = SelectedContainer switch
        {
            ContainerType.Glass => (218, 229, 236, 48, 150, 174, 190),
            ContainerType.Ceramic => (236, 231, 220, 255, 190, 181, 162),
            ContainerType.Metal => (196, 201, 207, 255, 126, 137, 151),
            ContainerType.Wood => (190, 148, 105, 255, 126, 83, 47),
            ContainerType.CoconutShell => (135, 92, 59, 255, 91, 58, 38),
            _ => (218, 229, 236, 48, 150, 174, 190)
        };
        ContainerBrush = new SolidColorBrush(Color.FromArgb((byte)a, (byte)r, (byte)g, (byte)b));
        ContainerBorderBrush = new SolidColorBrush(Color.FromRgb((byte)br, (byte)bg, (byte)bb));
        ContainerGuidance = _containerGuidanceService.GetGuidance(SelectedContainer);
    }

    private static Brush BrushFromHex(string hex)
    {
        var converter = new BrushConverter();
        return (Brush)(converter.ConvertFromString(hex) ?? Brushes.Ivory);
    }

    private static string WaxName(WaxType type) => type switch
    {
        WaxType.Soy => "Соевый", WaxType.Coconut => "Кокосовый", WaxType.SoyCoconut => "Соево-кокосовый",
        WaxType.Beeswax => "Пчелиный", WaxType.Gel => "Гелевый", WaxType.Paraffin => "Парафин", _ => type.ToString()
    };

    private CandleRecipe ToRecipe()
    {
        return new CandleRecipe
        {
            Id = _state.CurrentRecipe.Id,
            Name = RecipeName,
            CreatedAt = _state.CurrentRecipe.CreatedAt,
            WaxComponents = WaxComponents.Select(x => new WaxComponent { Type = x.Type, MassGrams = x.MassGrams }).ToList(),
            Wick = new WickConfiguration
            {
                Type = SelectedWickType,
                WoodSpecies = SelectedWoodSpecies,
                HolderType = SelectedWickType == WickType.Cotton ? WickHolderType.MetalSustainer : WickHolderType.WoodenWickClip,
                Count = WickCount,
                Size = WickSize,
                HasAdhesiveSticker = true
            },
            Container = new ContainerSelection { Type = SelectedContainer },
            AromaticAdditives = new AromaticAdditiveSelection
            {
                CandleFragranceAdded = CandleFragranceAdded,
                AromaOilAdded = AromaOilAdded
            },
            Decorations = Enum.GetValues<DecorationType>().Select(type => new DecorationSelection
            {
                Type = type,
                IsSelected = type switch
                {
                    DecorationType.DriedFlowers => DriedFlowers,
                    DecorationType.Cinnamon => Cinnamon,
                    DecorationType.DriedCitrus => DriedCitrus,
                    DecorationType.CoffeeBeans => CoffeeBeans,
                    DecorationType.WaxDecor => WaxDecor,
                    _ => false
                }
            }).ToList()
        };
    }

    private void UpdateCurrentRecipeName() => _state.CurrentRecipe.Name = RecipeName;

    private void NewRecipe()
    {
        _state.CurrentRecipe = new CandleRecipe();
        RecipeName = "Моя свеча";
        WaxComponents.Clear();
        AddInitialWax();
        SelectedWickType = WickType.Cotton;
        SelectedWoodSpecies = WoodSpecies.Beech;
        SelectedContainer = ContainerType.Glass;
        WickCount = 1;
        WickSize = "Не выбран";
        CandleFragranceAdded = false;
        AromaOilAdded = false;
        DriedFlowers = false;
        Cinnamon = false;
        DriedCitrus = false;
        CoffeeBeans = false;
        WaxDecor = false;
        StatusMessage = "Создана новая рецептура.";
        RefreshAnalysis();
    }

    private void SaveRecipe()
    {
        var recipe = ToRecipe();
        var existingIndex = _state.SavedRecipes.FindIndex(x => x.Id == recipe.Id);
        if (existingIndex >= 0)
            _state.SavedRecipes[existingIndex] = recipe.Copy();
        else
            _state.SavedRecipes.Add(recipe.Copy());
        _state.CurrentRecipe = recipe.Copy();
        RefreshRecipes();
        StatusMessage = "Рецепт сохранён в разделе «Мои рецепты». Сохраните состояние в файл, чтобы перенести данные на другой компьютер.";
    }

    private void RefreshRecipes()
    {
        SavedRecipes.Clear();
        foreach (var recipe in _state.SavedRecipes.OrderByDescending(x => x.CreatedAt))
        {
            var mass = recipe.WaxComponents.Sum(x => x.MassGrams);
            SavedRecipes.Add(new RecipeListItemViewModel(recipe.Id, recipe.Name, $"{recipe.WaxComponents.Count} компонентов · {mass:0.##} г воска"));
        }
    }

    private void OpenRecipeDetails(object? parameter)
    {
        if (parameter is not RecipeListItemViewModel item)
            return;

        var recipe = _state.SavedRecipes.FirstOrDefault(x => x.Id == item.Id);

        if (recipe is null)
            return;

        RecipeDetailsRequested?.Invoke(recipe.Copy());
    }

    public void EditRecipeFromDetails(CandleRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        ApplyRecipe(recipe.Copy());
        StatusMessage = $"Открыта рецептура «{recipe.Name}» для редактирования.";
    }
    private void LoadRecipe(object? parameter)
    {
        if (parameter is not RecipeListItemViewModel item)
            return;
        var recipe = _state.SavedRecipes.FirstOrDefault(x => x.Id == item.Id);
        if (recipe is null)
            return;
        ApplyRecipe(recipe.Copy());
        StatusMessage = $"Загружен рецепт «{recipe.Name}».";
    }

    private void DeleteRecipe(object? parameter)
    {
        if (parameter is not RecipeListItemViewModel item)
            return;
        var recipe = _state.SavedRecipes.FirstOrDefault(x => x.Id == item.Id);
        if (recipe is null)
            return;
        _state.SavedRecipes.Remove(recipe);
        RefreshRecipes();
        StatusMessage = $"Рецепт «{recipe.Name}» удалён из списка.";
    }

    private void ApplyRecipe(CandleRecipe recipe)
    {
        _state.CurrentRecipe = recipe.Copy();
        RecipeName = recipe.Name;
        WaxComponents.Clear();
        foreach (var wax in recipe.WaxComponents)
            WaxComponents.Add(new WaxComponentViewModel(wax.Type, wax.MassGrams, RefreshAnalysis));
        SelectedWickType = recipe.Wick.Type;
        SelectedWoodSpecies = recipe.Wick.WoodSpecies;
        SelectedContainer = recipe.Container.Type;
        WickCount = recipe.Wick.Count;
        WickSize = recipe.Wick.Size;
        CandleFragranceAdded = recipe.AromaticAdditives.CandleFragranceAdded;
        AromaOilAdded = recipe.AromaticAdditives.AromaOilAdded;
        DriedFlowers = IsDecorationSelected(recipe, DecorationType.DriedFlowers);
        Cinnamon = IsDecorationSelected(recipe, DecorationType.Cinnamon);
        DriedCitrus = IsDecorationSelected(recipe, DecorationType.DriedCitrus);
        CoffeeBeans = IsDecorationSelected(recipe, DecorationType.CoffeeBeans);
        WaxDecor = IsDecorationSelected(recipe, DecorationType.WaxDecor);
        RefreshAnalysis();
    }

    private static bool IsDecorationSelected(CandleRecipe recipe, DecorationType type)
        => recipe.Decorations.Any(x => x.Type == type && x.IsSelected);

    private async Task SaveStateAsync()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Сохранить состояние CandleAssistant",
            Filter = "Файл состояния CandleAssistant (*.json)|*.json",
            FileName = "candleassistant-state.json"
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _state.CurrentRecipe = ToRecipe();
            _state.Settings.UserMode = UserMode;
            await _storage.SaveAsync(dialog.FileName, _state);
            StatusMessage = "Состояние приложения сохранено.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить состояние: {ex.Message}", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadStateAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Загрузить состояние CandleAssistant",
            Filter = "Файл состояния CandleAssistant (*.json)|*.json"
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _state = await _storage.LoadAsync(dialog.FileName);
            ApplyRecipe(_state.CurrentRecipe);
            UserMode = _state.Settings.UserMode;
            RefreshRecipes();
            StatusMessage = "Состояние приложения загружено.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить состояние: {ex.Message}", "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ShowHelp()
    {
        const string help = "CandleAssistant — помощник свечевара\n\n" +
            "1. Добавьте один или несколько восков и укажите массу каждого компонента.\n" +
            "2. Выберите фитиль, ёмкость, ароматическую добавку и декор.\n" +
            "3. Следите за изменением цвета, заключением о совместимости и предупреждениями.\n" +
            "4. Сохраните рецептуру в «Мои рецепты».\n" +
            "5. Кнопками «Сохранить состояние» и «Загрузить состояние» переносите всю работу в JSON-файле.\n\n" +
            "Цвет смеси является ориентировочной визуализацией. Статус совместимости не заменяет испытание готовой свечи. Отсутствие предупреждений не означает подтверждение безопасности.";
        MessageBox.Show(help, "Справка CandleAssistant", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}



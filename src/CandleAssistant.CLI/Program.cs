using System.Globalization;
using System.Text;
using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Models;
using CandleAssistant.Core.Services;
using CandleAssistant.Infrastructure.Persistence;

internal static class Program
{
    private static readonly WaxMixtureCalculator Calculator = new();
    private static readonly WaxCompatibilityChecker Compatibility = new();
    private static readonly SafetyAnalyzer Safety = new();
    private static readonly ContainerGuidanceService ContainerGuidance = new();
    private static readonly JsonStateStorage Storage = new();

    private static ApplicationState state = new()
    {
        CurrentRecipe = new CandleRecipe
        {
            Name = "Моя свеча",
            WaxComponents = [new WaxComponent { Type = WaxType.Soy, MassGrams = 180 }]
        }
    };

    private static async Task<int> Main(string[] args)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            if (args.Length == 0 || args[0] is "menu" or "--menu")
            {
                await MainMenu();
                return 0;
            }

            if (args[0] is "--help" or "-h" or "help")
            {
                Help();
                return 0;
            }

            return await RunCommand(args);
        }
        catch (Exception ex)
        {
            Error($"Ошибка: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunCommand(string[] args)
    {
        if (args.Length < 2)
        {
            Help();
            return 2;
        }

        switch (args[0].ToLowerInvariant())
        {
            case "init":
                await Storage.SaveAsync(args[1], new ApplicationState());
                Ok($"Создан файл: {Path.GetFullPath(args[1])}");
                return 0;

            case "calculate":
                PrintCalculation((await Storage.LoadAsync(args[1])).CurrentRecipe);
                return 0;

            case "check":
                PrintAnalysis((await Storage.LoadAsync(args[1])).CurrentRecipe);
                return 0;

            default:
                Help();
                return 2;
        }
    }

    private static async Task MainMenu()
    {
        while (true)
        {
            Header();
            var recipe = state.CurrentRecipe;

            Console.WriteLine($"Текущая свеча: {recipe.Name}");
            Console.WriteLine($"Воска: {Calculator.Calculate(recipe.WaxComponents).TotalMassGrams:0.##} г | Сохранённых рецептов: {state.SavedRecipes.Count}");
            Console.WriteLine();
            Console.WriteLine("1. Конструктор текущей свечи");
            Console.WriteLine("2. Мои рецепты");
            Console.WriteLine("3. Сохранить состояние в файл");
            Console.WriteLine("4. Загрузить состояние из файла");
            Console.WriteLine("5. Настройки");
            Console.WriteLine("6. Справка");
            Console.WriteLine("0. Выход");

            switch (Choice("Ваш выбор: ", 0, 6))
            {
                case 1: EditRecipe(); break;
                case 2: ManageRecipes(); break;
                case 3: await SaveState(); break;
                case 4: await LoadState(); break;
                case 5: Settings(); break;
                case 6: Help(); Pause(); break;
                case 0:
                    Console.WriteLine("Работа завершена.");
                    return;
            }
        }
    }

    private static void EditRecipe()
    {
        while (true)
        {
            Header();
            var r = state.CurrentRecipe;

            Console.WriteLine($"РЕЦЕПТ: {r.Name}");
            Console.WriteLine($"Масса воска: {r.WaxComponents.Sum(x => x.MassGrams):0.##} г");
            Console.WriteLine();
            Console.WriteLine("1. Название свечи");
            Console.WriteLine("2. Восковая смесь");
            Console.WriteLine("3. Фитиль");
            Console.WriteLine("4. Ёмкость");
            Console.WriteLine("5. Ароматические добавки");
            Console.WriteLine("6. Декорации");
            Console.WriteLine("7. Заметки к рецепту");
            Console.WriteLine("8. Рассчитать восковую смесь");
            Console.WriteLine("9. Проверить совместимость и безопасность");
            Console.WriteLine("10. Сохранить рецепт в «Мои рецепты»");
            Console.WriteLine("11. Создать новую рецептуру");
            Console.WriteLine("0. Назад");

            switch (Choice("Ваш выбор: ", 0, 11))
            {
                case 1:
                    r.Name = Text("Название свечи: ", r.Name);
                    Ok("Название обновлено.");
                    break;

                case 2: EditWaxes(); break;
                case 3: EditWick(); break;
                case 4: EditContainer(); break;
                case 5: EditAdditives(); break;
                case 6: EditDecorations(); break;

                case 7:
                    r.Notes = Text("Заметки: ", r.Notes);
                    Ok("Заметки обновлены.");
                    break;

                case 8:
                    PrintCalculation(r);
                    Pause();
                    break;

                case 9:
                    PrintAnalysis(r);
                    Pause();
                    break;

                case 10:
                    SaveRecipe();
                    Pause();
                    break;

                case 11:
                    if (YesNo("Создать новую рецептуру? (д/н): "))
                        NewRecipe();
                    break;

                case 0:
                    return;
            }
        }
    }

    private static void EditWaxes()
    {
        while (true)
        {
            Header();
            Console.WriteLine("ВОСКОВАЯ СМЕСЬ");

            var summary = Calculator.Calculate(state.CurrentRecipe.WaxComponents);

            if (summary.Shares.Count == 0)
                Console.WriteLine("Компоненты не добавлены.");

            foreach (var x in summary.Shares)
                Console.WriteLine($"{WaxName(x.Type)} — {x.MassGrams:0.##} г ({x.Percentage:0.##}%)");

            Console.WriteLine($"Всего: {summary.TotalMassGrams:0.##} г | Цвет: {summary.ApproximateColorHex}");
            Console.WriteLine();
            Console.WriteLine("1. Добавить или изменить воск");
            Console.WriteLine("2. Удалить воск");
            Console.WriteLine("0. Назад");

            switch (Choice("Ваш выбор: ", 0, 2))
            {
                case 1:
                    var type = ChooseWax();
                    if (type is null)
                        break;

                    var existing = state.CurrentRecipe.WaxComponents
                        .FirstOrDefault(x => x.Type == type.Value);

                    var mass = DecimalValue(
                        $"Новая масса {WaxName(type.Value)} в граммах: ",
                        existing?.MassGrams ?? 20m);

                    if (mass <= 0)
                    {
                        Warn("Масса должна быть больше нуля.");
                        Pause();
                        break;
                    }

                    if (existing is null)
                    {
                        state.CurrentRecipe.WaxComponents.Add(
                            new WaxComponent
                            {
                                Type = type.Value,
                                MassGrams = mass
                            });
                    }
                    else
                    {
                        existing.MassGrams = mass;
                    }

                    Ok("Восковая смесь обновлена.");
                    break;

                case 2:
                    var list = state.CurrentRecipe.WaxComponents;

                    if (list.Count == 0)
                    {
                        Warn("Нет компонентов для удаления.");
                        Pause();
                        break;
                    }

                    for (var i = 0; i < list.Count; i++)
                        Console.WriteLine($"{i + 1}. {WaxName(list[i].Type)} — {list[i].MassGrams:0.##} г");

                    Console.WriteLine("0. Отмена");

                    var n = Choice("Номер: ", 0, list.Count);

                    if (n > 0)
                    {
                        list.RemoveAt(n - 1);
                        Ok("Компонент удалён.");
                    }
                    break;

                case 0:
                    return;
            }

            Pause();
        }
    }

    private static WaxType? ChooseWax()
    {
        Console.WriteLine("1. Соевый");
        Console.WriteLine("2. Кокосовый");
        Console.WriteLine("3. Соево-кокосовый");
        Console.WriteLine("4. Пчелиный");
        Console.WriteLine("5. Гелевый");
        Console.WriteLine("6. Парафин");
        Console.WriteLine("0. Отмена");

        return Choice("Выберите воск: ", 0, 6) switch
        {
            1 => WaxType.Soy,
            2 => WaxType.Coconut,
            3 => WaxType.SoyCoconut,
            4 => WaxType.Beeswax,
            5 => WaxType.Gel,
            6 => WaxType.Paraffin,
            _ => null
        };
    }

    private static void EditWick()
    {
        var w = state.CurrentRecipe.Wick;

        Console.WriteLine("1. Хлопковый (белый)");
        Console.WriteLine("2. Деревянный (коричневый)");

        w.Type = Choice("Тип фитиля: ", 1, 2) == 1
            ? WickType.Cotton
            : WickType.Wooden;

        if (w.Type == WickType.Wooden)
        {
            Console.WriteLine("1. Бук");
            Console.WriteLine("2. Вишня");
            Console.WriteLine("3. Другая порода");

            w.WoodSpecies = Choice("Порода дерева: ", 1, 3) switch
            {
                1 => WoodSpecies.Beech,
                2 => WoodSpecies.Cherry,
                _ => WoodSpecies.Other
            };

            Console.WriteLine("1. Держатель-клипса");
            Console.WriteLine("2. Держатель не выбран");

            w.HolderType = Choice("Держатель: ", 1, 2) == 1
                ? WickHolderType.WoodenWickClip
                : WickHolderType.NotSelected;
        }
        else
        {
            w.HolderType = WickHolderType.MetalSustainer;
        }

        w.Size = Text("Размер / серия фитиля: ", w.Size);
        w.Count = Choice("Количество фитилей (1–5): ", 1, 5);
        w.HasAdhesiveSticker = YesNo("Используется стикер для фиксации? (д/н): ");

        Ok("Параметры фитиля сохранены.");
        Warn("Подходящий размер фитиля подтверждается испытанием готовой свечи.");
        Pause();
    }

    private static void EditContainer()
    {
        Console.WriteLine("1. Стекло");
        Console.WriteLine("2. Керамика");
        Console.WriteLine("3. Металл");
        Console.WriteLine("4. Дерево");
        Console.WriteLine("5. Кокосовая скорлупа");

        var type = Choice("Тип ёмкости: ", 1, 5) switch
        {
            1 => ContainerType.Glass,
            2 => ContainerType.Ceramic,
            3 => ContainerType.Metal,
            4 => ContainerType.Wood,
            _ => ContainerType.CoconutShell
        };

        state.CurrentRecipe.Container.Type = type;

        Console.WriteLine();
        Console.WriteLine(ContainerGuidance.GetGuidance(type));

        state.CurrentRecipe.Container.PurchaseNotes =
            Text("Заметки о покупке: ", state.CurrentRecipe.Container.PurchaseNotes);

        Ok("Ёмкость обновлена.");
        Pause();
    }

    private static void EditAdditives()
    {
        var a = state.CurrentRecipe.AromaticAdditives;

        a.CandleFragranceAdded = YesNo(
            $"Добавлена готовая аромаотдушка? Сейчас {YesNoText(a.CandleFragranceAdded)} (д/н): ");

        a.AromaOilAdded = YesNo(
            $"Добавлено аромамасло? Сейчас {YesNoText(a.AromaOilAdded)} (д/н): ");

        if (a.CandleFragranceAdded || a.AromaOilAdded)
        {
            Warn("Приложение хранит только факт добавления категории. Назначение конкретного продукта для свечей и его совместимость нужно проверить отдельно.");
        }

        Pause();
    }

    private static void EditDecorations()
    {
        foreach (var type in Enum.GetValues<DecorationType>())
        {
            var current = state.CurrentRecipe.Decorations
                .FirstOrDefault(x => x.Type == type);

            var selected = current?.IsSelected ?? false;

            var value = YesNo(
                $"{DecorationName(type)} — сейчас {YesNoText(selected)}. Выбрать? (д/н): ");

            if (current is null)
            {
                state.CurrentRecipe.Decorations.Add(
                    new DecorationSelection
                    {
                        Type = type,
                        IsSelected = value
                    });
            }
            else
            {
                current.IsSelected = value;
            }
        }

        PrintWarnings(Safety.Analyze(state.CurrentRecipe));
        Pause();
    }

    private static void SaveRecipe()
    {
        var recipe = state.CurrentRecipe.Copy();

        var index = state.SavedRecipes.FindIndex(x => x.Id == recipe.Id);

        if (index >= 0)
            state.SavedRecipes[index] = recipe;
        else
            state.SavedRecipes.Add(recipe);

        state.CurrentRecipe = recipe.Copy();

        Ok(index >= 0
            ? "Сохранённая рецептура обновлена."
            : "Рецепт добавлен в «Мои рецепты».");
    }

    private static void NewRecipe()
    {
        state.CurrentRecipe = new CandleRecipe
        {
            Name = "Моя свеча",
            WaxComponents =
            [
                new WaxComponent
                {
                    Type = WaxType.Soy,
                    MassGrams = 180
                }
            ]
        };

        Ok("Создана новая рецептура. Сохранённые рецепты не удалены.");
    }

    private static void ManageRecipes()
    {
        while (true)
        {
            Header();
            Console.WriteLine("МОИ РЕЦЕПТЫ");

            if (state.SavedRecipes.Count == 0)
            {
                Console.WriteLine("Сохранённых рецептов пока нет.");
                Pause();
                return;
            }

            for (var i = 0; i < state.SavedRecipes.Count; i++)
            {
                var r = state.SavedRecipes[i];

                Console.WriteLine(
                    $"{i + 1}. {r.Name} — {r.WaxComponents.Sum(x => x.MassGrams):0.##} г воска");
            }

            Console.WriteLine("0. Назад");

            var number = Choice("Номер рецепта: ", 0, state.SavedRecipes.Count);

            if (number == 0)
                return;

            var recipe = state.SavedRecipes[number - 1];

            RecipeMenu(recipe);
        }
    }

    private static void RecipeMenu(CandleRecipe recipe)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine($"РЕЦЕПТ: {recipe.Name}");
            Console.WriteLine("1. Посмотреть подробности");
            Console.WriteLine("2. Загрузить в конструктор");
            Console.WriteLine("3. Удалить рецепт");
            Console.WriteLine("0. Назад");

            switch (Choice("Ваш выбор: ", 0, 3))
            {
                case 1:
                    PrintRecipe(recipe);
                    Pause();
                    break;

                case 2:
                    state.CurrentRecipe = recipe.Copy();
                    Ok("Рецепт загружен в конструктор.");
                    Pause();
                    return;

                case 3:
                    if (YesNo("Удалить выбранный рецепт? (д/н): "))
                    {
                        state.SavedRecipes.Remove(recipe);
                        Ok("Рецепт удалён.");
                    }
                    return;

                case 0:
                    return;
            }
        }
    }

    private static void Settings()
    {
        Console.WriteLine($"Текущий режим: {state.Settings.UserMode}");
        Console.WriteLine("1. Начинающий");
        Console.WriteLine("2. Профессиональный");
        Console.WriteLine("3. Переключить контекстные подсказки");
        Console.WriteLine("0. Назад");

        switch (Choice("Ваш выбор: ", 0, 3))
        {
            case 1:
                state.Settings.UserMode = "Начинающий";
                Ok("Выбран режим начинающего.");
                break;

            case 2:
                state.Settings.UserMode = "Профессиональный";
                Ok("Выбран профессиональный режим.");
                break;

            case 3:
                state.Settings.ShowContextHints =
                    !state.Settings.ShowContextHints;

                Ok($"Подсказки: {YesNoText(state.Settings.ShowContextHints)}.");
                break;
        }

        Pause();
    }

    private static void PrintCalculation(CandleRecipe recipe)
    {
        Header();

        var result = Calculator.Calculate(recipe.WaxComponents);

        Console.WriteLine($"РАСЧЁТ: {recipe.Name}");
        Console.WriteLine($"Общая масса: {result.TotalMassGrams:0.##} г");
        Console.WriteLine($"Приблизительный цвет: {result.ApproximateColorHex}");

        foreach (var x in result.Shares)
        {
            Console.WriteLine(
                $"• {WaxName(x.Type)}: {x.MassGrams:0.##} г ({x.Percentage:0.##}%)");
        }

        Console.WriteLine(
            "Цвет — ориентировочная визуализация, а не прогноз фактического оттенка воска.");
    }

    private static void PrintAnalysis(CandleRecipe recipe)
    {
        Header();

        Console.WriteLine($"ПРОВЕРКА: {recipe.Name}");

        var report = Compatibility.Check(recipe);

        Console.WriteLine(
            $"Статус совместимости: {StatusName(report.OverallStatus)}");

        Console.WriteLine(report.Summary);

        foreach (var f in report.Findings)
        {
            Console.WriteLine();
            Console.WriteLine($"[{StatusName(f.Status)}] {f.Title}");
            Console.WriteLine(f.Message);

            if (!string.IsNullOrWhiteSpace(f.SourceUrl))
                Console.WriteLine($"Источник: {f.SourceUrl}");
        }

        Console.WriteLine();
        PrintWarnings(Safety.Analyze(recipe));

        Console.WriteLine(
            "Автоматическая проверка не подтверждает безопасность готового изделия. Необходимы испытания.");
    }

    private static void PrintWarnings(IReadOnlyList<SafetyWarning> warnings)
    {
        Console.WriteLine("ПРЕДУПРЕЖДЕНИЯ БЕЗОПАСНОСТИ");

        if (warnings.Count == 0)
        {
            Console.WriteLine(
                "Предупреждения не сформированы. Это не подтверждает безопасность свечи.");
            return;
        }

        foreach (var w in warnings)
        {
            Console.WriteLine(
                $"[{(w.IsCritical ? "ОПАСНОСТЬ" : "ВНИМАНИЕ")}] {w.Title}: {w.Message}");
        }
    }

    private static void PrintRecipe(CandleRecipe recipe)
    {
        Header();

        Console.WriteLine($"РЕЦЕПТ: {recipe.Name}");
        Console.WriteLine($"Создан: {recipe.CreatedAt:dd.MM.yyyy HH:mm}");

        var sum = Calculator.Calculate(recipe.WaxComponents);

        Console.WriteLine($"Общая масса воска: {sum.TotalMassGrams:0.##} г");

        foreach (var x in sum.Shares)
        {
            Console.WriteLine(
                $"• {WaxName(x.Type)} — {x.MassGrams:0.##} г ({x.Percentage:0.##}%)");
        }

        Console.WriteLine($"Фитиль: {WickName(recipe.Wick)}");
        Console.WriteLine($"Размер: {recipe.Wick.Size}");
        Console.WriteLine($"Количество: {recipe.Wick.Count}");
        Console.WriteLine($"Держатель: {HolderName(recipe.Wick.HolderType)}");
        Console.WriteLine($"Стикер: {YesNoText(recipe.Wick.HasAdhesiveSticker)}");
        Console.WriteLine($"Ёмкость: {ContainerName(recipe.Container.Type)}");

        Console.WriteLine(
            $"Аромаотдушка: {YesNoText(recipe.AromaticAdditives.CandleFragranceAdded)}");

        Console.WriteLine(
            $"Аромамасло: {YesNoText(recipe.AromaticAdditives.AromaOilAdded)}");

        var decor = recipe.Decorations
            .Where(x => x.IsSelected)
            .Select(x => DecorationName(x.Type))
            .ToList();

        Console.WriteLine(
            $"Декор: {(decor.Count == 0 ? "не выбран" : string.Join(", ", decor))}");

        Console.WriteLine(
            $"Заметки: {(string.IsNullOrWhiteSpace(recipe.Notes) ? "нет" : recipe.Notes)}");
    }

    private static async Task SaveState()
    {
        var path = Text(
            "Путь к файлу [candleassistant-state.json]: ",
            "candleassistant-state.json");

        try
        {
            await Storage.SaveAsync(path, state);
            Ok($"Состояние сохранено: {Path.GetFullPath(path)}");
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Error(ex.Message);
        }

        Pause();
    }

    private static async Task LoadState()
    {
        var path = Text(
            "Путь к JSON-файлу [candleassistant-state.json]: ",
            "candleassistant-state.json");

        if (!File.Exists(path))
        {
            Warn("Файл не найден.");
            Pause();
            return;
        }

        if (!YesNo("Текущие несохранённые данные будут заменены. Продолжить? (д/н): "))
            return;

        try
        {
            state = await Storage.LoadAsync(path);
            Ok($"Состояние загружено. Рецептов: {state.SavedRecipes.Count}.");
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            Error(ex.Message);
        }

        Pause();
    }

    private static void Help()
    {
        Header();

        Console.WriteLine("CANDLEASSISTANT — КОНСОЛЬНЫЙ ПОМОЩНИК СВЕЧЕВАРА");
        Console.WriteLine();
        Console.WriteLine("Запуск интерактивного меню:");
        Console.WriteLine("dotnet run --project src/CandleAssistant.CLI");
        Console.WriteLine();
        Console.WriteLine("Дополнительные команды:");
        Console.WriteLine("dotnet run --project src/CandleAssistant.CLI -- init state.json");
        Console.WriteLine("dotnet run --project src/CandleAssistant.CLI -- calculate state.json");
        Console.WriteLine("dotnet run --project src/CandleAssistant.CLI -- check state.json");
        Console.WriteLine();
        Console.WriteLine("Интерактивное меню позволяет создавать и редактировать свечи,");
        Console.WriteLine("проверять состав, управлять рецептами и сохранять состояние в JSON.");
    }

    private static string WaxName(WaxType t) => t switch
    {
        WaxType.Soy => "Соевый воск",
        WaxType.Coconut => "Кокосовый воск",
        WaxType.SoyCoconut => "Соево-кокосовый воск",
        WaxType.Beeswax => "Пчелиный воск",
        WaxType.Gel => "Гелевый воск",
        WaxType.Paraffin => "Парафин",
        _ => t.ToString()
    };

    private static string WickName(WickConfiguration w) =>
        w.Type == WickType.Cotton
            ? "Хлопковый, белый"
            : $"Деревянный, коричневый ({WoodName(w.WoodSpecies)})";

    private static string WoodName(WoodSpecies t) => t switch
    {
        WoodSpecies.Beech => "бук",
        WoodSpecies.Cherry => "вишня",
        _ => "другая порода"
    };

    private static string HolderName(WickHolderType t) => t switch
    {
        WickHolderType.MetalSustainer => "металлический держатель-сустейнер",
        WickHolderType.WoodenWickClip => "клипса для деревянного фитиля",
        _ => "не выбран"
    };

    private static string ContainerName(ContainerType t) => t switch
    {
        ContainerType.Glass => "стеклянная",
        ContainerType.Ceramic => "керамическая",
        ContainerType.Metal => "металлическая",
        ContainerType.Wood => "деревянная",
        _ => "кокосовая скорлупа"
    };

    private static string DecorationName(DecorationType t) => t switch
    {
        DecorationType.DriedFlowers => "Сухоцветы",
        DecorationType.Cinnamon => "Палочка корицы",
        DecorationType.DriedCitrus => "Сушёные цитрусы",
        DecorationType.CoffeeBeans => "Кофейные зёрна",
        DecorationType.WaxDecor => "Восковой декор",
        _ => "Другой декор"
    };

    private static string StatusName(CompatibilityStatus s) => s switch
    {
        CompatibilityStatus.NoData => "Недостаточно данных",
        CompatibilityStatus.RequiresTesting => "Требуется тестирование",
        CompatibilityStatus.NotRecommended => "Не рекомендуется",
        _ => s.ToString()
    };

    private static int Choice(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            var s = Console.ReadLine();

            if (s is null)
                return min;

            if (int.TryParse(s.Trim(), out var n) && n >= min && n <= max)
                return n;

            Warn($"Введите число от {min} до {max}.");
        }
    }

    private static decimal DecimalValue(string prompt, decimal fallback)
    {
        while (true)
        {
            Console.Write(prompt);
            var s = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(s))
                return fallback;

            if (decimal.TryParse(
                s.Trim().Replace(',', '.'),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var n))
                return n;

            Warn("Введите число, например 120 или 12,5.");
        }
    }

    private static string Text(string prompt, string fallback)
    {
        Console.Write(prompt);
        var s = Console.ReadLine();
        return string.IsNullOrWhiteSpace(s) ? fallback : s.Trim();
    }

    private static bool YesNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var s = Console.ReadLine()?.Trim().ToLowerInvariant();

            if (s is "д" or "да" or "y" or "yes")
                return true;

            if (s is "н" or "нет" or "n" or "no" or null)
                return false;

            Warn("Введите «д» или «н».");
        }
    }

    private static string YesNoText(bool value) => value ? "да" : "нет";

    private static void Header()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.DarkYellow;

        Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
        Console.WriteLine("║                     CANDLEASSISTANT                       ║");
        Console.WriteLine("║                УМНЫЙ ПОМОЩНИК СВЕЧЕВАРА                   ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════╝");

        Console.ResetColor();
        Console.WriteLine();
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.Write("Нажмите Enter, чтобы продолжить...");
        Console.ReadLine();
    }

    private static void Ok(string s)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(s);
        Console.ResetColor();
    }

    private static void Warn(string s)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(s);
        Console.ResetColor();
    }

    private static void Error(string s)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Ошибка: {s}");
        Console.ResetColor();
    }
}
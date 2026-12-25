using CandleAssistant.Core.Enums;

namespace CandleAssistant.WPF.ViewModels;

public sealed class WaxComponentViewModel : ObservableObject
{
    private decimal _massGrams;
    private readonly Action _onChanged;

    public WaxComponentViewModel(WaxType type, decimal massGrams, Action onChanged)
    {
        Type = type;
        _massGrams = massGrams;
        _onChanged = onChanged;
    }

    public WaxType Type { get; }
    public string Name => Type switch
    {
        WaxType.Soy => "Соевый",
        WaxType.Coconut => "Кокосовый",
        WaxType.SoyCoconut => "Соево-кокосовый",
        WaxType.Beeswax => "Пчелиный",
        WaxType.Gel => "Гелевый",
        WaxType.Paraffin => "Парафин",
        _ => Type.ToString()
    };

    public decimal MassGrams
    {
        get => _massGrams;
        set
        {
            var normalized = Math.Max(0, value);
            if (SetProperty(ref _massGrams, normalized))
            {
                OnPropertyChanged(nameof(MassText));
                _onChanged();
            }
        }
    }

    public string MassText
    {
        get => MassGrams.ToString("0.##");
        set
        {
            if (decimal.TryParse(value, out var parsed))
                MassGrams = parsed;
        }
    }

    public string PercentageText { get; private set; } = "0%";

    public void UpdatePercentage(decimal total)
    {
        PercentageText = total <= 0 ? "0%" : $"{MassGrams / total * 100m:0.#}%";
        OnPropertyChanged(nameof(PercentageText));
    }
}

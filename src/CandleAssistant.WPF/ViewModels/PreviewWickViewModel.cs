using System.Windows.Media;
using CandleAssistant.Core.Enums;

namespace CandleAssistant.WPF.ViewModels;

public sealed class PreviewWickViewModel
{
    public PreviewWickViewModel(WickType type)
    {
        WickBrush = type == WickType.Cotton
            ? Brushes.WhiteSmoke
            : new SolidColorBrush(Color.FromRgb(128, 77, 43));
        WickBorderBrush = type == WickType.Cotton
            ? new SolidColorBrush(Color.FromRgb(180, 180, 180))
            : new SolidColorBrush(Color.FromRgb(91, 52, 29));
        WickWidth = type == WickType.Cotton ? 3 : 8;
    }

    public Brush WickBrush { get; }
    public Brush WickBorderBrush { get; }
    public double WickWidth { get; }
}

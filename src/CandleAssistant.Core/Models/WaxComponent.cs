using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed class WaxComponent
{
    public WaxType Type { get; set; }
    public decimal MassGrams { get; set; }
}

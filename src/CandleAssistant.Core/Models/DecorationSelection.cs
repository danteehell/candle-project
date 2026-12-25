using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed class DecorationSelection
{
    public DecorationType Type { get; set; }
    public bool IsSelected { get; set; }
}

using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed class ContainerSelection
{
    public ContainerType Type { get; set; } = ContainerType.Glass;
    public string PurchaseNotes { get; set; } = string.Empty;
}

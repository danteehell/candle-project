using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed class WickConfiguration
{
    public WickType Type { get; set; } = WickType.Cotton;
    public WoodSpecies WoodSpecies { get; set; } = WoodSpecies.Beech;
    public WickHolderType HolderType { get; set; } = WickHolderType.MetalSustainer;
    public string Size { get; set; } = "Не выбран";
    public int Count { get; set; } = 1;
    public bool HasAdhesiveSticker { get; set; } = true;
}

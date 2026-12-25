using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

/// <summary>
/// Stores only the fact that an additive category is present. It is not a product catalogue.
/// </summary>
public sealed class AromaticAdditiveSelection
{
    public bool CandleFragranceAdded { get; set; }
    public bool AromaOilAdded { get; set; }
    public decimal? TotalMassGrams { get; set; }
}

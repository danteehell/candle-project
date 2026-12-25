namespace CandleAssistant.Core.Models;

public sealed record WaxMixtureSummary(
    decimal TotalMassGrams,
    IReadOnlyList<WaxShare> Shares,
    string ApproximateColorHex);

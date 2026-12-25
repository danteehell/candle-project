using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed record CompatibilityReport(
    CompatibilityStatus OverallStatus,
    string Summary,
    IReadOnlyList<CompatibilityFinding> Findings);

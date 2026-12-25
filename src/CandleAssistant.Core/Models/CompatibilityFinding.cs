using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed record CompatibilityFinding(
    string Title,
    CompatibilityStatus Status,
    string Message,
    string? SourceUrl = null);

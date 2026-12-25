namespace CandleAssistant.Core.Models;

public sealed record SafetyWarning(string Title, string Message, bool IsCritical = false);

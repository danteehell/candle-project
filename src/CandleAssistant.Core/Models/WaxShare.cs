using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed record WaxShare(WaxType Type, decimal MassGrams, decimal Percentage);

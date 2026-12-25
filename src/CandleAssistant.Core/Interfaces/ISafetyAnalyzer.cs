using CandleAssistant.Core.Models;

namespace CandleAssistant.Core.Interfaces;

public interface ISafetyAnalyzer
{
    IReadOnlyList<SafetyWarning> Analyze(CandleRecipe recipe);
}

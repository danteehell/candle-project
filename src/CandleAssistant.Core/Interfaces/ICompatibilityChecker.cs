using CandleAssistant.Core.Models;

namespace CandleAssistant.Core.Interfaces;

public interface ICompatibilityChecker
{
    CompatibilityReport Check(CandleRecipe recipe);
}

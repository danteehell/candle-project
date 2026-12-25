namespace CandleAssistant.Core.Models;

public sealed class ApplicationState
{
    public int SchemaVersion { get; set; } = 1;
    public CandleRecipe CurrentRecipe { get; set; } = new();
    public List<CandleRecipe> SavedRecipes { get; set; } = [];
    public AppSettings Settings { get; set; } = new();
}

using CandleAssistant.Core.Enums;
using CandleAssistant.Core.Models;
using CandleAssistant.Infrastructure.Persistence;

namespace CandleAssistant.Tests;

public sealed class JsonStateStorageTests
{
    [Fact]
    public async Task SaveAndLoad_RestoresCurrentRecipeAndSavedRecipes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"candleassistant-{Guid.NewGuid():N}.json");
        try
        {
            var state = new ApplicationState
            {
                CurrentRecipe = new CandleRecipe
                {
                    Name = "Тестовая свеча",
                    WaxComponents = [new WaxComponent { Type = WaxType.Soy, MassGrams = 100 }]
                },
                SavedRecipes = [new CandleRecipe { Name = "Сохранённый рецепт" }]
            };

            var storage = new JsonStateStorage();
            await storage.SaveAsync(path, state);
            var loaded = await storage.LoadAsync(path);

            Assert.Equal("Тестовая свеча", loaded.CurrentRecipe.Name);
            Assert.Single(loaded.CurrentRecipe.WaxComponents);
            Assert.Single(loaded.SavedRecipes);
            Assert.Equal("Сохранённый рецепт", loaded.SavedRecipes[0].Name);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}

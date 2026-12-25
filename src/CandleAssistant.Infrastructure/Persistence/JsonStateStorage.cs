using System.Text.Json;
using System.Text.Json.Serialization;
using CandleAssistant.Core.Interfaces;
using CandleAssistant.Core.Models;

namespace CandleAssistant.Infrastructure.Persistence;

public sealed class JsonStateStorage : IStateStorage
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task SaveAsync(string path, ApplicationState state, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(state);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
        await JsonSerializer.SerializeAsync(stream, state, Options, cancellationToken);
    }

    public async Task<ApplicationState> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Файл состояния не найден.", fullPath);

        await using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        var state = await JsonSerializer.DeserializeAsync<ApplicationState>(stream, Options, cancellationToken);
        if (state is null)
            throw new InvalidDataException("Файл не содержит корректного состояния CandleAssistant.");
        if (state.SchemaVersion != 1)
            throw new InvalidDataException($"Неподдерживаемая версия файла состояния: {state.SchemaVersion}.");

        state.CurrentRecipe ??= new CandleRecipe();
        state.SavedRecipes ??= [];
        state.Settings ??= new AppSettings();
        return state;
    }
}

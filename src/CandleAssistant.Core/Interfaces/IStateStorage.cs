using CandleAssistant.Core.Models;

namespace CandleAssistant.Core.Interfaces;

public interface IStateStorage
{
    Task SaveAsync(string path, ApplicationState state, CancellationToken cancellationToken = default);
    Task<ApplicationState> LoadAsync(string path, CancellationToken cancellationToken = default);
}

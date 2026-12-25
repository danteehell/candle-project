namespace CandleAssistant.Core.Models;

public sealed class AppSettings
{
    public string Theme { get; set; } = "Светлая";
    public string UserMode { get; set; } = "Начинающий";
    public bool ShowContextHints { get; set; } = true;
}

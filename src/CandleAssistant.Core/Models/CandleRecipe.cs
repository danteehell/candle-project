using CandleAssistant.Core.Enums;

namespace CandleAssistant.Core.Models;

public sealed class CandleRecipe
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Новая свеча";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<WaxComponent> WaxComponents { get; set; } = [];
    public WickConfiguration Wick { get; set; } = new();
    public ContainerSelection Container { get; set; } = new();
    public AromaticAdditiveSelection AromaticAdditives { get; set; } = new();
    public List<DecorationSelection> Decorations { get; set; } = [];
    public string Notes { get; set; } = string.Empty;

    public CandleRecipe Copy()
    {
        return new CandleRecipe
        {
            Id = Id,
            Name = Name,
            CreatedAt = CreatedAt,
            WaxComponents = WaxComponents.Select(x => new WaxComponent { Type = x.Type, MassGrams = x.MassGrams }).ToList(),
            Wick = new WickConfiguration
            {
                Type = Wick.Type,
                WoodSpecies = Wick.WoodSpecies,
                HolderType = Wick.HolderType,
                Size = Wick.Size,
                Count = Wick.Count,
                HasAdhesiveSticker = Wick.HasAdhesiveSticker
            },
            Container = new ContainerSelection { Type = Container.Type, PurchaseNotes = Container.PurchaseNotes },
            AromaticAdditives = new AromaticAdditiveSelection
            {
                CandleFragranceAdded = AromaticAdditives.CandleFragranceAdded,
                AromaOilAdded = AromaticAdditives.AromaOilAdded,
                TotalMassGrams = AromaticAdditives.TotalMassGrams
            },
            Decorations = Decorations.Select(x => new DecorationSelection { Type = x.Type, IsSelected = x.IsSelected }).ToList(),
            Notes = Notes
        };
    }
}

using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.Core.Game.Data.Definitions;
using HunterPie.Core.Game.Enums;
using HunterPie.UI.Overlay.Enums;
using HunterPie.UI.Overlay.ViewModels;

namespace HunterPie.UI.Overlay.Widgets.KinsectExtracts.ViewModels;

#nullable enable
public class KinsectExtractsViewModel(KinsectExtractsWidgetConfig config) : WidgetViewModel(config, "Kinsect Extracts Widget", WidgetType.ClickThrough)
{
    private const string UNKNOWN_PARTS = "—";

    public KinsectExtractsWidgetConfig Config { get; } = config;

    public KinsectExtractViewModel Attack { get; } = new(KinsectBuff.Attack);

    public KinsectExtractViewModel Speed { get; } = new(KinsectBuff.Speed);

    public KinsectExtractViewModel Defense { get; } = new(KinsectBuff.Defense);

    public KinsectExtractViewModel Heal { get; } = new(KinsectBuff.Heal);

    /// <summary>
    /// Name of the target, null when there is no target
    /// </summary>
    public string? MonsterName { get; private set => SetValue(ref field, value); }

    public bool IsVisible { get; private set => SetValue(ref field, value); }

    public bool HasHeal { get; private set => SetValue(ref field, value); }

    public bool IsTriple { get; private set => SetValue(ref field, value); }

    public void SetTarget(string? name, KinsectExtractDefinition? extracts)
    {
        MonsterName = name;

        foreach (KinsectExtractViewModel extract in new[] { Attack, Speed, Defense, Heal })
        {
            string? parts = extracts?.GetParts(extract.Buff);
            extract.Parts = string.IsNullOrEmpty(parts) ? UNKNOWN_PARTS : parts;
        }

        HasHeal = !string.IsNullOrEmpty(extracts?.Heal);
    }

    public void SetTimers(double attack, double speed, double defense)
    {
        Attack.SetTimer(attack);
        Speed.SetTimer(speed);
        Defense.SetTimer(defense);
        IsTriple = Attack.IsActive && Speed.IsActive && Defense.IsActive;
    }

    public void UpdateVisibility(bool isHunting, bool hasInsectGlaive) =>
        IsVisible = isHunting
            && hasInsectGlaive
            && (MonsterName is not null || !Config.ShowOnlyWithTarget.Value);
}

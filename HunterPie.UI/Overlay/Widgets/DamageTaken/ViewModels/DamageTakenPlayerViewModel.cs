using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.Core.Settings.Types;
using HunterPie.UI.Architecture;
using HunterPie.UI.Overlay.Widgets.Damage.ViewModels;

namespace HunterPie.UI.Overlay.Widgets.DamageTaken.ViewModels;

public class DamageTakenPlayerViewModel(DamageTakenWidgetConfig config, Color color) : ViewModel
{
    public DamageTakenWidgetConfig Config { get; } = config;

    public DamageBarViewModel Bar { get; } = new(color);

    public string Name { get; set => SetValue(ref field, value); } = string.Empty;

    public bool IsUser { get; set => SetValue(ref field, value); }

    public bool IsVisible { get; set => SetValue(ref field, value); } = true;

    /// <summary>
    /// Whether this player's health can be read. If not, the numbers are unknown instead of zero.
    /// </summary>
    public bool IsAvailable { get; set => SetValue(ref field, value); }

    public double Total { get; set => SetValue(ref field, value); }

    public double? LastHit { get; set => SetValue(ref field, value); }

    public double Health { get; set => SetValue(ref field, value); }

    public double MaxHealth { get; set => SetValue(ref field, value); }

    public double HealthPercentage { get; set => SetValue(ref field, value); }

    public void SetHealth(double health, double maxHealth)
    {
        Health = health;
        MaxHealth = maxHealth;
        HealthPercentage = maxHealth > 0
            ? System.Math.Clamp(health / maxHealth * 100, 0, 100)
            : 0;
    }
}

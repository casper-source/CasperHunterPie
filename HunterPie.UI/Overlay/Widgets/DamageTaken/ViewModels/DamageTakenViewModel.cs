using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.UI.Overlay.Enums;
using HunterPie.UI.Overlay.ViewModels;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace HunterPie.UI.Overlay.Widgets.DamageTaken.ViewModels;

public class DamageTakenViewModel(DamageTakenWidgetConfig config) : WidgetViewModel(config, "Damage Taken Widget", WidgetType.ClickThrough)
{
    public DamageTakenWidgetConfig Config { get; } = config;

    public ObservableCollection<DamageTakenPlayerViewModel> Players { get; } = new();

    public bool InHuntingZone { get; set => SetValue(ref field, value); }

    public double Total { get; set => SetValue(ref field, value); }

    /// <summary>
    /// Whether the total covers every player in the table
    /// </summary>
    public bool IsTotalComplete { get; set => SetValue(ref field, value); }

    /// <summary>
    /// Updates everything that depends on more than one player: total, bars, visibility and order
    /// </summary>
    public void Refresh()
    {
        double highest = Players.Select(it => it.Total)
            .DefaultIfEmpty()
            .Max();

        foreach (DamageTakenPlayerViewModel player in Players)
        {
            player.Bar.Percentage = highest > 0 ? player.Total / highest * 100 : 0;
            player.IsVisible = player.IsUser || !Config.ShowOnlySelf.Value;
        }

        Total = Players.Sum(it => it.Total);
        IsTotalComplete = Players.All(it => it.IsAvailable);

        DamageTakenPlayerViewModel[] sorted = Players.OrderByDescending(it => it.IsAvailable)
            .ThenByDescending(it => Math.Round(it.Total))
            .ToArray();

        for (int i = 0; i < sorted.Length; i++)
        {
            int current = Players.IndexOf(sorted[i]);

            if (current != i)
                Players.Move(current, i);
        }
    }
}

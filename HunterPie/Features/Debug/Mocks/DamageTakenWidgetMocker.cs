using HunterPie.Core.Architecture;
using HunterPie.Core.Client;
using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.Core.Game.Entity.Player.Vitals;
using HunterPie.UI.Architecture.Test;
using HunterPie.UI.Overlay.Service;
using HunterPie.UI.Overlay.Views;
using HunterPie.UI.Overlay.Widgets.DamageTaken.ViewModels;
using System;
using System.Collections.Generic;
using System.Windows.Threading;

namespace HunterPie.Features.Debug.Mocks;

internal class DamageTakenWidgetMocker : IWidgetMocker
{
    private readonly Random _random = new();
    private readonly Dictionary<DamageTakenPlayerViewModel, DamageTakenTracker> _trackers = new();
    private DispatcherTimer? _timer;

    public Observable<bool> Setting => ClientConfig.Config.Development.MockDamageTakenWidget;

    public WidgetView Mock(IOverlay overlay)
    {
        _timer?.Stop();
        _trackers.Clear();

        var config = new DamageTakenWidgetConfig();
        var colors = new DamageMeterWidgetConfig();
        var viewModel = new DamageTakenViewModel(config) { InHuntingZone = true };

        AddPlayer(viewModel, new(config, colors.PlayerSelf) { Name = "Player 1", IsUser = true }, 200);
        AddPlayer(viewModel, new(config, colors.PlayerSecond) { Name = "Player 2" }, 150);
        AddPlayer(viewModel, new(config, colors.PlayerThird) { Name = "Player 3" }, 150);
        // Shows how a player without health data looks like
        viewModel.Players.Add(new(config, colors.PlayerFourth) { Name = "Player 4" });
        viewModel.Refresh();

        config.ShowOnlySelf.PropertyChanged += (_, _) => viewModel.UIThread.BeginInvoke(viewModel.Refresh);

        _timer = MockBehavior.Run(() => Simulate(viewModel));
        _timer.Start();

        return overlay.Register(viewModel);
    }

    private void AddPlayer(DamageTakenViewModel viewModel, DamageTakenPlayerViewModel player, double maxHealth)
    {
        player.IsAvailable = true;
        _trackers.Add(player, new DamageTakenTracker());
        SetHealth(player, maxHealth, maxHealth);
        viewModel.Players.Add(player);
    }

    private void Simulate(DamageTakenViewModel viewModel)
    {
        foreach (DamageTakenPlayerViewModel player in _trackers.Keys)
        {
            double health = player.Health <= 0
                ? player.MaxHealth
                : _random.NextDouble() switch
                {
                    < 0.2 => Math.Max(0, player.Health - _random.Next(10, 80)),
                    < 0.5 => Math.Min(player.MaxHealth, player.Health + 15),
                    _ => player.Health
                };

            SetHealth(player, health, player.MaxHealth);
        }

        viewModel.Refresh();
    }

    private void SetHealth(DamageTakenPlayerViewModel player, double health, double maxHealth)
    {
        DamageTakenTracker tracker = _trackers[player];

        tracker.Update(health, maxHealth, player.Config.MinimumHit.Current);
        player.SetHealth(health, maxHealth);
        player.Total = tracker.Total;
        player.LastHit = tracker.LastHit;
    }
}

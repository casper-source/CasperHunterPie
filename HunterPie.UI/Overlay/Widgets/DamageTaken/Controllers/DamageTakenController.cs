using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.Core.Game;
using HunterPie.Core.Game.Entity.Game.Quest;
using HunterPie.Core.Game.Entity.Party;
using HunterPie.Core.Game.Entity.Player.Vitals;
using HunterPie.Core.Game.Enums;
using HunterPie.Core.Game.Events;
using HunterPie.UI.Overlay.Widgets.Damage.Helpers;
using HunterPie.UI.Overlay.Widgets.DamageTaken.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace HunterPie.UI.Overlay.Widgets.DamageTaken.Controllers;

#nullable enable
public class DamageTakenController : IContextHandler
{
    private readonly IContext _context;
    private readonly DamageTakenViewModel _viewModel;
    private readonly DamageTakenWidgetConfig _config;

    // Everything below is only accessed from the UI thread
    private readonly Dictionary<IPartyMember, DamageTakenPlayerViewModel> _members = new();
    private readonly Dictionary<IPartyMember, DamageTakenTracker> _memberTrackers = new();
    private readonly Dictionary<IPartyMember, EventHandler<HealthChangeEventArgs>> _memberHealthHandlers = new();
    private readonly DamageTakenTracker _selfTracker = new();
    private bool _isFrozen;

    public DamageTakenController(
        IContext context,
        DamageTakenViewModel viewModel,
        DamageTakenWidgetConfig config)
    {
        _context = context;
        _viewModel = viewModel;
        _config = config;

        HookEvents();

        IHealthComponent health = _context.Game.Player.Health;
        double current = health.Current;
        double max = health.Max;
        RunOnUi(() =>
        {
            UpdateVisibility();
            _selfTracker.Update(current, max, _config.MinimumHit.Current);
            Restart();
        });
    }

    public void HookEvents()
    {
        _context.Game.Player.Health.OnHealthChange += OnHealthChange;
        _context.Game.Player.Party.OnMemberJoin += OnMemberJoin;
        _context.Game.Player.Party.OnMemberLeave += OnMemberLeave;
        _context.Game.Player.OnVillageEnter += OnVillageStateUpdate;
        _context.Game.Player.OnVillageLeave += OnVillageStateUpdate;
        _context.Game.Player.OnStageUpdate += OnStageUpdate;
        _context.Game.OnQuestStart += OnQuestStart;
        _context.Game.OnQuestEnd += OnQuestEnd;
        _config.ShowOnlySelf.PropertyChanged += OnShowOnlySelfChange;
    }

    public void UnhookEvents()
    {
        _context.Game.Player.Health.OnHealthChange -= OnHealthChange;
        _context.Game.Player.Party.OnMemberJoin -= OnMemberJoin;
        _context.Game.Player.Party.OnMemberLeave -= OnMemberLeave;
        _context.Game.Player.OnVillageEnter -= OnVillageStateUpdate;
        _context.Game.Player.OnVillageLeave -= OnVillageStateUpdate;
        _context.Game.Player.OnStageUpdate -= OnStageUpdate;
        _context.Game.OnQuestStart -= OnQuestStart;
        _context.Game.OnQuestEnd -= OnQuestEnd;
        _config.ShowOnlySelf.PropertyChanged -= OnShowOnlySelfChange;
        UnhookMemberHealth();
    }

    private void UnhookMemberHealth()
    {
        foreach ((IPartyMember member, EventHandler<HealthChangeEventArgs> handler) in _memberHealthHandlers)
            if (member.Health is { } health)
                health.OnHealthChange -= handler;

        _memberHealthHandlers.Clear();
    }

    private void RunOnUi(Action action) => _viewModel.UIThread.BeginInvoke(action);

    private void OnHealthChange(object? sender, HealthChangeEventArgs e) => RunOnUi(() =>
    {
        // Keeps the results of the last quest on screen
        if (_isFrozen)
            return;

        _selfTracker.Update(e.Health, e.MaxHealth, _config.MinimumHit.Current);

        foreach ((IPartyMember member, DamageTakenPlayerViewModel player) in _members)
            if (member.IsMyself)
                UpdateSelf(player, e.Health, e.MaxHealth);

        _viewModel.Refresh();
    });

    private void OnMemberJoin(object? sender, IPartyMember e) => RunOnUi(() =>
    {
        if (_isFrozen)
            return;

        AddMember(e);
        _viewModel.Refresh();
    });

    private void OnMemberLeave(object? sender, IPartyMember e) => RunOnUi(() =>
    {
        if (_isFrozen || !_members.Remove(e, out DamageTakenPlayerViewModel? player))
            return;

        if (_memberHealthHandlers.Remove(e, out EventHandler<HealthChangeEventArgs>? handler) && e.Health is { } health)
            health.OnHealthChange -= handler;

        _memberTrackers.Remove(e);
        _viewModel.Players.Remove(player);
        _viewModel.Refresh();
    });

    private void OnQuestStart(object? sender, IQuest e) => RunOnUi(() =>
    {
        UpdateVisibility();
        Restart();
    });

    private void OnQuestEnd(object? sender, QuestEndEventArgs e) => RunOnUi(() => _isFrozen = true);

    private void OnStageUpdate(object? sender, EventArgs e) => RunOnUi(() =>
    {
        UpdateVisibility();

        if (_context.Game.Quest is null)
            Restart();
    });

    private void OnVillageStateUpdate(object? sender, EventArgs e) => RunOnUi(UpdateVisibility);

    private void OnShowOnlySelfChange(object? sender, PropertyChangedEventArgs e) => RunOnUi(_viewModel.Refresh);

    private void UpdateVisibility() =>
        _viewModel.InHuntingZone = _context.Game.Player.InHuntingZone || _context.Game.Quest is not null;

    private void Restart()
    {
        _isFrozen = false;
        _selfTracker.Reset();
        UnhookMemberHealth();
        _memberTrackers.Clear();
        _members.Clear();
        _viewModel.Players.Clear();

        foreach (IPartyMember member in _context.Game.Player.Party.Members)
            AddMember(member);

        _viewModel.Refresh();
    }

    private void AddMember(IPartyMember member)
    {
        if (member.Type != MemberType.Player || _members.ContainsKey(member))
            return;

        var player = new DamageTakenPlayerViewModel(
            config: _config,
            color: PlayerConfigHelper.GetColorFromPlayer(
                game: _context.Process.Type,
                slot: member.Slot,
                isSelf: member.IsMyself
            )
        )
        {
            Name = member.Name,
            IsUser = member.IsMyself,
        };

        if (member.IsMyself)
        {
            UpdateSelf(player, _context.Game.Player.Health.Current, _context.Game.Player.Health.Max);
        }
        else if (member.Health is { } memberHealth)
        {
            var tracker = new DamageTakenTracker();
            _memberTrackers[member] = tracker;

            if (memberHealth.Max > 0)
            {
                tracker.Update(memberHealth.Current, memberHealth.Max, _config.MinimumHit.Current);
                UpdateMember(player, tracker, memberHealth.Current, memberHealth.Max);
            }

            EventHandler<HealthChangeEventArgs> handler = (_, e) => OnMemberHealthChange(member, e);
            _memberHealthHandlers[member] = handler;
            memberHealth.OnHealthChange += handler;
        }

        _members.Add(member, player);
        _viewModel.Players.Add(player);
    }

    private void OnMemberHealthChange(IPartyMember member, HealthChangeEventArgs e) => RunOnUi(() =>
    {
        if (_isFrozen
            || !_members.TryGetValue(member, out DamageTakenPlayerViewModel? player)
            || !_memberTrackers.TryGetValue(member, out DamageTakenTracker? tracker))
            return;

        tracker.Update(e.Health, e.MaxHealth, _config.MinimumHit.Current);
        UpdateMember(player, tracker, e.Health, e.MaxHealth);
        _viewModel.Refresh();
    });

    private void UpdateSelf(DamageTakenPlayerViewModel player, double health, double maxHealth) =>
        UpdateMember(player, _selfTracker, health, maxHealth);

    private static void UpdateMember(
        DamageTakenPlayerViewModel player,
        DamageTakenTracker tracker,
        double health,
        double maxHealth)
    {
        player.IsAvailable = maxHealth > 0;
        player.Total = tracker.Total;
        player.LastHit = tracker.LastHit;
        player.SetHealth(health, maxHealth);
    }
}

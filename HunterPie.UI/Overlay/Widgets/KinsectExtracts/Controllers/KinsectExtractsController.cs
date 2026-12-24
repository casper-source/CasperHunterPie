using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.Core.Game;
using HunterPie.Core.Game.Data.Repository;
using HunterPie.Core.Game.Entity.Enemy;
using HunterPie.Core.Game.Entity.Game.Quest;
using HunterPie.Core.Game.Entity.Player.Classes;
using HunterPie.Core.Game.Enums;
using HunterPie.Core.Game.Events;
using HunterPie.Core.Game.Services.Monster;
using HunterPie.Core.Game.Services.Monster.Events;
using HunterPie.UI.Overlay.Widgets.KinsectExtracts.ViewModels;
using HunterPie.UI.Overlay.Widgets.Monster.Adapters;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace HunterPie.UI.Overlay.Widgets.KinsectExtracts.Controllers;

#nullable enable
public class KinsectExtractsController : IContextHandler
{
    private readonly IContext _context;
    private readonly ITargetDetectionService _targetDetectionService;
    private readonly KinsectExtractsViewModel _viewModel;
    private readonly KinsectExtractsWidgetConfig _config;
    private readonly MonsterWidgetConfig _monsterConfig;

    // Everything below is only accessed from the UI thread
    private readonly HashSet<IMonster> _monsters = new();
    private IInsectGlaive? _weapon;
    private bool _isUnhooked;

    public KinsectExtractsController(
        IContext context,
        ITargetDetectionService targetDetectionService,
        KinsectExtractsViewModel viewModel,
        KinsectExtractsWidgetConfig config,
        MonsterWidgetConfig monsterConfig)
    {
        _context = context;
        _targetDetectionService = targetDetectionService;
        _viewModel = viewModel;
        _config = config;
        _monsterConfig = monsterConfig;

        HookEvents();

        RunOnUi(() =>
        {
            foreach (IMonster monster in _context.Game.Monsters.ToArray())
                AddMonster(monster);

            SetWeapon(_context.Game.Player.Weapon);
            UpdateTarget();
        });
    }

    public void HookEvents()
    {
        _context.Game.OnMonsterSpawn += OnMonsterSpawn;
        _context.Game.OnMonsterDespawn += OnMonsterDespawn;
        _context.Game.OnQuestStart += OnQuestStart;
        _context.Game.OnQuestEnd += OnQuestEnd;
        _context.Game.Player.OnWeaponChange += OnWeaponChange;
        _context.Game.Player.OnStageUpdate += OnStageUpdate;
        _context.Game.Player.OnVillageEnter += OnStageUpdate;
        _context.Game.Player.OnVillageLeave += OnStageUpdate;
        _targetDetectionService.OnTargetChanged += OnInferredTargetChange;
        _monsterConfig.TargetMode.PropertyChanged += OnTargetSettingChange;
        _monsterConfig.IsTargetingEnabled.PropertyChanged += OnTargetSettingChange;
        _config.ShowOnlyWithTarget.PropertyChanged += OnTargetSettingChange;
    }

    public void UnhookEvents()
    {
        _context.Game.OnMonsterSpawn -= OnMonsterSpawn;
        _context.Game.OnMonsterDespawn -= OnMonsterDespawn;
        _context.Game.OnQuestStart -= OnQuestStart;
        _context.Game.OnQuestEnd -= OnQuestEnd;
        _context.Game.Player.OnWeaponChange -= OnWeaponChange;
        _context.Game.Player.OnStageUpdate -= OnStageUpdate;
        _context.Game.Player.OnVillageEnter -= OnStageUpdate;
        _context.Game.Player.OnVillageLeave -= OnStageUpdate;
        _targetDetectionService.OnTargetChanged -= OnInferredTargetChange;
        _monsterConfig.TargetMode.PropertyChanged -= OnTargetSettingChange;
        _monsterConfig.IsTargetingEnabled.PropertyChanged -= OnTargetSettingChange;
        _config.ShowOnlyWithTarget.PropertyChanged -= OnTargetSettingChange;

        _viewModel.UIThread.BeginInvoke(() =>
        {
            _isUnhooked = true;
            SetWeapon(null);

            foreach (IMonster monster in _monsters.ToArray())
                RemoveMonster(monster);
        });
    }

    private void RunOnUi(Action action) => _viewModel.UIThread.BeginInvoke(() =>
    {
        // Events queued before unhooking must not subscribe to anything again
        if (!_isUnhooked)
            action();
    });

    private void OnMonsterSpawn(object? sender, IMonster e) => RunOnUi(() =>
    {
        AddMonster(e);
        UpdateTarget();
    });

    private void OnMonsterDespawn(object? sender, IMonster e) => RunOnUi(() =>
    {
        RemoveMonster(e);
        UpdateTarget();
    });

    private void OnWeaponChange(object? sender, WeaponChangeEventArgs e) => RunOnUi(() =>
    {
        SetWeapon(e.NewWeapon);
        UpdateVisibility();
    });

    private void OnQuestStart(object? sender, IQuest e) => RunOnUi(UpdateVisibility);

    private void OnQuestEnd(object? sender, QuestEndEventArgs e) => RunOnUi(UpdateVisibility);

    private void OnStageUpdate(object? sender, EventArgs e) => RunOnUi(UpdateVisibility);

    private void OnInferredTargetChange(object? sender, InferTargetChangedEventArgs e) => RunOnUi(UpdateTarget);

    private void OnTargetSettingChange(object? sender, PropertyChangedEventArgs e) => RunOnUi(UpdateTarget);

    private void OnMonsterTargetChange(object? sender, MonsterTargetEventArgs e) => RunOnUi(UpdateTarget);

    private void OnMonsterDeath(object? sender, EventArgs e) => RunOnUi(UpdateTarget);

    private void OnTimerChange(object? sender, InsectGlaiveBuffTimerChangeEventArgs e) => RunOnUi(UpdateTimers);

    private void AddMonster(IMonster monster)
    {
        if (!_monsters.Add(monster))
            return;

        monster.OnTargetChange += OnMonsterTargetChange;
        monster.OnDeath += OnMonsterDeath;
    }

    private void RemoveMonster(IMonster monster)
    {
        if (!_monsters.Remove(monster))
            return;

        monster.OnTargetChange -= OnMonsterTargetChange;
        monster.OnDeath -= OnMonsterDeath;
    }

    private void SetWeapon(IWeapon? weapon)
    {
        if (_weapon is { } previous)
        {
            previous.OnAttackTimerChange -= OnTimerChange;
            previous.OnSpeedTimerChange -= OnTimerChange;
            previous.OnDefenseTimerChange -= OnTimerChange;
        }

        _weapon = weapon as IInsectGlaive;

        if (_weapon is { } current)
        {
            current.OnAttackTimerChange += OnTimerChange;
            current.OnSpeedTimerChange += OnTimerChange;
            current.OnDefenseTimerChange += OnTimerChange;
        }

        UpdateTimers();
    }

    private void UpdateTimers() => _viewModel.SetTimers(
        attack: _weapon?.AttackTimer ?? 0,
        speed: _weapon?.SpeedTimer ?? 0,
        defense: _weapon?.DefenseTimer ?? 0
    );

    private void UpdateTarget()
    {
        IMonster? target = FindTarget();

        _viewModel.SetTarget(
            name: target?.Name,
            extracts: target is null ? null : KinsectExtractRepository.FindBy(target.Id)
        );
        UpdateVisibility();
    }

    /// <summary>
    /// Uses the same target as the monster widget. While that has none, for example because
    /// nothing is locked on, the monster being fought is used instead.
    /// </summary>
    private IMonster? FindTarget()
    {
        IMonster[] alive = _monsters.Where(it => it.Health > 0)
            .ToArray();

        return alive.FirstOrDefault(it => MonsterTargetAdapter.Adapt(
                config: _monsterConfig,
                lockOnTarget: it.Target,
                manualTarget: it.ManualTarget,
                inferredTarget: _targetDetectionService.Infer(it)
            ) == Target.Self)
            ?? alive.FirstOrDefault(it => _targetDetectionService.Infer(it) == Target.Self);
    }

    private void UpdateVisibility() => _viewModel.UpdateVisibility(
        isHunting: _context.Game.Player.InHuntingZone || _context.Game.Quest is not null,
        hasInsectGlaive: _weapon is not null
    );
}

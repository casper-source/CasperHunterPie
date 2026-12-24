using HunterPie.Core.Client;
using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.Core.Domain.Enums;
using HunterPie.Core.Game;
using HunterPie.Integrations.Datasources.Common.Monster;
using HunterPie.UI.Architecture.Overlay;
using HunterPie.UI.Overlay;
using HunterPie.UI.Overlay.Service;
using HunterPie.UI.Overlay.Views;
using HunterPie.UI.Overlay.Widgets.KinsectExtracts.Controllers;
using HunterPie.UI.Overlay.Widgets.KinsectExtracts.ViewModels;
using System.Numerics;
using System.Threading.Tasks;

namespace HunterPie.Features.Overlay.Widgets;

internal class KinsectExtractsWidgetInitializer(IOverlay overlay) : IWidgetInitializer
{
    private readonly IOverlay _overlay = overlay;

    private WeightedTargetDetectionService? _targetDetectionService;
    private IContextHandler? _handler;
    private WidgetView? _view;

    public GameProcessType SupportedGames => GameProcessType.MonsterHunterWorld;

    public Task LoadAsync(IContext context)
    {
        KinsectExtractsWidgetConfig config = ClientConfigHelper.DeferOverlayConfig(
            game: context.Process.Type,
            it => it.KinsectExtractsWidget
        );

        if (!config.Initialize)
            return Task.CompletedTask;

        var viewModel = new KinsectExtractsViewModel(config);

        // World positions are in centimeters
        _targetDetectionService = new WeightedTargetDetectionService(
            context: context,
            distanceFunc: static (player, monster) => Vector3.Distance(player, monster) / 100.0f
        );
        _targetDetectionService.Initialize();

        _view = _overlay.Register(viewModel);
        _handler = new KinsectExtractsController(
            context: context,
            targetDetectionService: _targetDetectionService,
            viewModel: viewModel,
            config: config,
            monsterConfig: ClientConfigHelper.DeferOverlayConfig(
                game: context.Process.Type,
                it => it.BossesWidget
            )
        );

        return Task.CompletedTask;
    }

    public void Unload()
    {
        _overlay.Unregister(_view);
        _handler?.UnhookEvents();
        _handler = null;
        _targetDetectionService?.Dispose();
        _targetDetectionService = null;
    }
}

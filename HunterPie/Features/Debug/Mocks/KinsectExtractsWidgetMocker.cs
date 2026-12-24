using HunterPie.Core.Architecture;
using HunterPie.Core.Client;
using HunterPie.Core.Client.Configuration.Overlay;
using HunterPie.Core.Game.Data.Repository;
using HunterPie.UI.Architecture.Test;
using HunterPie.UI.Overlay.Service;
using HunterPie.UI.Overlay.Views;
using HunterPie.UI.Overlay.Widgets.KinsectExtracts.ViewModels;
using System.Windows.Threading;

namespace HunterPie.Features.Debug.Mocks;

internal class KinsectExtractsWidgetMocker : IWidgetMocker
{
    private const int CYCLE_SECONDS = 40;

    private DispatcherTimer? _timer;

    public Observable<bool> Setting => ClientConfig.Config.Development.MockKinsectExtractsWidget;

    public WidgetView Mock(IOverlay overlay)
    {
        _timer?.Stop();

        var viewModel = new KinsectExtractsViewModel(new KinsectExtractsWidgetConfig());
        int elapsed = 0;

        Simulate(viewModel, elapsed);
        _timer = MockBehavior.Run(() => Simulate(viewModel, ++elapsed));
        _timer.Start();

        return overlay.Register(viewModel);
    }

    /// <summary>
    /// Collects the extracts one by one, holds the triple buff, loses it and moves to the other monster
    /// </summary>
    private static void Simulate(KinsectExtractsViewModel viewModel, int elapsed)
    {
        (int id, string name) = elapsed / CYCLE_SECONDS % 2 == 0
            ? (0, "Anjanath")
            : (1, "Rathalos");
        int second = elapsed % CYCLE_SECONDS;

        viewModel.SetTarget(name, KinsectExtractRepository.FindBy(id));

        if (second >= 12)
            viewModel.SetTimers(CYCLE_SECONDS - 4 - second, CYCLE_SECONDS - 4 - second, CYCLE_SECONDS - 4 - second);
        else
            viewModel.SetTimers(
                attack: second >= 2 ? 60 - second : 0,
                speed: 0,
                defense: second >= 6 ? 45 - second : 0
            );

        viewModel.UpdateVisibility(isHunting: true, hasInsectGlaive: true);
    }
}

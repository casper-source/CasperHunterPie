using HunterPie.Core.Game.Enums;
using HunterPie.UI.Architecture;
using System;

namespace HunterPie.UI.Overlay.Widgets.KinsectExtracts.ViewModels;

public class KinsectExtractViewModel(KinsectBuff buff) : ViewModel
{
    public KinsectBuff Buff { get; } = buff;

    /// <summary>
    /// Monster parts that give this extract
    /// </summary>
    public string Parts { get; set => SetValue(ref field, value); } = string.Empty;

    /// <summary>
    /// Whole seconds left, rounded up so it only reaches zero when the buff ends
    /// </summary>
    public double TimeLeft { get; private set => SetValue(ref field, value); }

    public bool IsActive { get; private set => SetValue(ref field, value); }

    public void SetTimer(double seconds)
    {
        TimeLeft = Math.Ceiling(Math.Max(0, seconds));
        IsActive = TimeLeft > 0;
    }
}

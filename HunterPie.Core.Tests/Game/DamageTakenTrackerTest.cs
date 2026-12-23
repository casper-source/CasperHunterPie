using HunterPie.Core.Game.Entity.Player.Vitals;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HunterPie.Core.Tests.Game;

[TestClass]
public class DamageTakenTrackerTest
{
    private const double MINIMUM_HIT = 5;

    private static DamageTakenTracker Track(params (double Health, double Max)[] samples)
    {
        var tracker = new DamageTakenTracker();

        foreach ((double health, double max) in samples)
            tracker.Update(health, max, MINIMUM_HIT);

        return tracker;
    }

    [TestMethod]
    public void FirstSample_IsNotDamage()
    {
        DamageTakenTracker tracker = Track((80, 150));

        Assert.AreEqual(0, tracker.Total);
        Assert.IsNull(tracker.LastHit);
    }

    [TestMethod]
    public void Healing_DoesNotReduceTotal()
    {
        DamageTakenTracker tracker = Track((150, 150), (100, 150), (150, 150), (120, 150));

        Assert.AreEqual(80, tracker.Total);
        Assert.AreEqual(30, tracker.LastHit);
    }

    [TestMethod]
    public void SmallDrops_CountTowardsTotalButNotLastHit()
    {
        DamageTakenTracker tracker = Track((150, 150), (110, 150), (109, 150), (108, 150));

        Assert.AreEqual(42, tracker.Total);
        Assert.AreEqual(40, tracker.LastHit);
    }

    [TestMethod]
    public void Faint_OnlyCountsRemainingHealth()
    {
        DamageTakenTracker tracker = Track((60, 150), (0, 150), (0, 100), (100, 100));

        Assert.AreEqual(60, tracker.Total);
        Assert.AreEqual(60, tracker.LastHit);
    }

    [TestMethod]
    public void LowerMaximumHealth_IsNotDamage()
    {
        // The maximum is updated before the current health
        DamageTakenTracker tracker = Track((150, 150), (150, 100), (100, 100), (90, 100));

        Assert.AreEqual(10, tracker.Total);
    }

    [TestMethod]
    public void LoadingScreen_IsNotDamage()
    {
        DamageTakenTracker tracker = Track((150, 150), (150, 0), (0, 0), (0, 150), (140, 150));

        Assert.AreEqual(0, tracker.Total);
    }

    [TestMethod]
    public void InvalidReads_AreIgnored()
    {
        DamageTakenTracker tracker = Track((150, 150), (double.NaN, 150), (-5, 150), (140, 150));

        Assert.AreEqual(10, tracker.Total);
    }

    [TestMethod]
    public void Reset_KeepsHealthAsStartingPoint()
    {
        DamageTakenTracker tracker = Track((150, 150), (100, 150));

        tracker.Reset();
        Assert.AreEqual(0, tracker.Total);
        Assert.IsNull(tracker.LastHit);

        tracker.Update(80, 150, MINIMUM_HIT);
        Assert.AreEqual(20, tracker.Total);
    }
}

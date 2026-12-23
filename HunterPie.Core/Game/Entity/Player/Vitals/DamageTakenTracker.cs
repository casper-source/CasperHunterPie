using System;

namespace HunterPie.Core.Game.Entity.Player.Vitals;

/// <summary>
/// Adds up health drops. The source of a drop is unknown, so this includes every kind of damage.
/// </summary>
public class DamageTakenTracker
{
    // The game never gets close to this, anything above it is a bad memory read
    private const double MAX_VALID_HEALTH = 1000;

    private double? _lastHealth;
    private double _lastMaxHealth;

    public double Total { get; private set; }

    public double? LastHit { get; private set; }

    /// <param name="health">Current health</param>
    /// <param name="maxHealth">Current maximum health</param>
    /// <param name="minimumHit">Smallest drop that counts as a hit, smaller drops only count towards the total</param>
    public void Update(double health, double maxHealth, double minimumHit)
    {
        // Health is unavailable (e.g. loading screens), the next valid value is a new starting point
        if (!double.IsFinite(maxHealth) || maxHealth is <= 0 or > MAX_VALID_HEALTH)
        {
            _lastHealth = null;
            return;
        }

        // Current and maximum health are updated separately, so they can be briefly out of sync
        if (!double.IsFinite(health) || health < 0 || health > maxHealth)
            return;

        // Health lost only because the maximum went down is not damage
        bool wasCappedByMaximum = maxHealth < _lastMaxHealth && health >= maxHealth;
        double drop = _lastHealth is { } lastHealth && !wasCappedByMaximum
            ? lastHealth - health
            : 0;

        _lastHealth = health;
        _lastMaxHealth = maxHealth;

        if (drop <= 0)
            return;

        Total += drop;

        if (drop >= minimumHit)
            LastHit = drop;
    }

    /// <summary>
    /// Clears the results but keeps the last known health as the starting point
    /// </summary>
    public void Reset()
    {
        Total = 0;
        LastHit = null;
    }
}

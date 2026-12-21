using System;

namespace RpgWowlike.Core.Life;

public enum LifePhase
{
    /// <summary>Alive and playing.</summary>
    Alive,

    /// <summary>Just died: the body is still in the world (falling over, death screen...).</summary>
    Corpse,

    /// <summary>The body was removed; waiting to come back.</summary>
    Gone,
}

/// <summary>
/// What happens between dying and coming back, measured from the moment of death:
/// after <see cref="CorpseSeconds"/> the body is removed (<see cref="CorpseRemoved"/>) and after
/// <see cref="RespawnSeconds"/> the unit comes back (<see cref="Respawned"/>). Enemies use
/// 2 s / 20 s; the player uses 3 s / 3 s (the death screen is the "corpse" time).
/// </summary>
public sealed class DeathCycle
{
    public DeathCycle(float corpseSeconds, float respawnSeconds)
    {
        if (corpseSeconds < 0f || respawnSeconds < corpseSeconds)
        {
            throw new ArgumentException("Times must satisfy 0 <= corpseSeconds <= respawnSeconds.");
        }

        CorpseSeconds = corpseSeconds;
        RespawnSeconds = respawnSeconds;
    }

    public float CorpseSeconds { get; }

    public float RespawnSeconds { get; }

    public LifePhase Phase { get; private set; } = LifePhase.Alive;

    public bool IsAlive => Phase == LifePhase.Alive;

    /// <summary>Seconds since death (0 while alive).</summary>
    public float SecondsSinceDeath { get; private set; }

    /// <summary>Seconds left until the respawn (0 while alive).</summary>
    public float SecondsUntilRespawn => IsAlive ? 0f : MathF.Max(0f, RespawnSeconds - SecondsSinceDeath);

    /// <summary>Fired when the body should disappear.</summary>
    public event Action? CorpseRemoved;

    /// <summary>Fired when the unit should come back (full health, at its spawn point).</summary>
    public event Action? Respawned;

    /// <summary>Starts the cycle. Ignored if already dead.</summary>
    public void Die()
    {
        if (!IsAlive)
        {
            return;
        }

        Phase = LifePhase.Corpse;
        SecondsSinceDeath = 0f;
    }

    public void Tick(float deltaSeconds)
    {
        if (IsAlive)
        {
            return;
        }

        SecondsSinceDeath += deltaSeconds;

        // A long frame can cross both marks at once: the corpse is always removed before the respawn.
        if (Phase == LifePhase.Corpse && SecondsSinceDeath >= CorpseSeconds)
        {
            Phase = LifePhase.Gone;
            CorpseRemoved?.Invoke();
        }

        if (Phase == LifePhase.Gone && SecondsSinceDeath >= RespawnSeconds)
        {
            Phase = LifePhase.Alive;
            SecondsSinceDeath = 0f;
            Respawned?.Invoke();
        }
    }
}

using System;

namespace RpgWowlike.Core.Abilities;

/// <summary>A countdown timer: <see cref="Start"/> it and it is ready again after the duration.</summary>
public sealed class Cooldown
{
    public float Duration { get; private set; }

    public float Remaining { get; private set; }

    public bool IsReady => Remaining <= 0f;

    /// <summary>Remaining / Duration, 1 right after starting and 0 when ready. Drives the sweep.</summary>
    public float FractionRemaining => Duration > 0f ? Remaining / Duration : 0f;

    public void Start(float duration)
    {
        if (duration < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration cannot be negative.");
        }

        Duration = duration;
        Remaining = duration;
    }

    public void Tick(float deltaSeconds) => Remaining = MathF.Max(0f, Remaining - deltaSeconds);
}

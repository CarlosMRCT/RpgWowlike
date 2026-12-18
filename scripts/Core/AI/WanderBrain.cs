using System;
using System.Numerics;

namespace RpgWowlike.Core.AI;

public enum WanderState
{
    Idle,
    Moving,
}

/// <summary>
/// Simple idle/wander behaviour around a home point (a tree): stand still for a few seconds,
/// walk to a random spot in the ring between <c>minRadius</c> and <c>maxRadius</c>, repeat.
/// Each new spot is at most 90 degrees around the ring from the current one, so the walk
/// never cuts through the middle (where the tree trunk is). A stationary brain never moves.
/// Works on the ground plane: the Y coordinate is ignored.
/// </summary>
public sealed class WanderBrain
{
    /// <summary>How close (in meters) counts as "arrived".</summary>
    public const float ArriveDistance = 0.3f;

    private readonly Vector3 _home;
    private readonly float _minRadius;
    private readonly float _maxRadius;
    private readonly float _minIdleSeconds;
    private readonly float _maxIdleSeconds;
    private readonly float _moveSpeed;
    private readonly Random _random;
    private float _timer;

    public WanderBrain(
        Vector3 home,
        float minRadius,
        float maxRadius,
        float minIdleSeconds,
        float maxIdleSeconds,
        float moveSpeed,
        bool stationary,
        Random random)
    {
        if (minRadius < 0 || maxRadius < minRadius)
        {
            throw new ArgumentException("Radii must satisfy 0 <= minRadius <= maxRadius.");
        }

        if (minIdleSeconds < 0 || maxIdleSeconds < minIdleSeconds)
        {
            throw new ArgumentException("Idle times must satisfy 0 <= minIdleSeconds <= maxIdleSeconds.");
        }

        if (moveSpeed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(moveSpeed), moveSpeed, "Move speed must be positive.");
        }

        _home = home;
        _minRadius = minRadius;
        _maxRadius = maxRadius;
        _minIdleSeconds = minIdleSeconds;
        _maxIdleSeconds = maxIdleSeconds;
        _moveSpeed = moveSpeed;
        _random = random;
        IsStationary = stationary;

        // Random first wait so a group of enemies does not start walking in sync.
        _timer = RandomIdleTime();
    }

    public bool IsStationary { get; }

    public WanderState State { get; private set; } = WanderState.Idle;

    /// <summary>Where the unit is walking to, or null while idle.</summary>
    public Vector3? Destination { get; private set; }

    /// <summary>
    /// Advances the behaviour by <paramref name="deltaSeconds"/> and returns the point the unit
    /// should walk towards this frame, or null if it should stand still.
    /// </summary>
    public Vector3? Update(float deltaSeconds, Vector3 position)
    {
        if (IsStationary)
        {
            return null;
        }

        _timer -= deltaSeconds;

        if (State == WanderState.Idle)
        {
            if (_timer > 0)
            {
                return null;
            }

            StartMoving(position);
            return Destination;
        }

        // Moving: stop on arrival, or if it takes too long (something is in the way).
        if (HorizontalDistance(position, Destination!.Value) <= ArriveDistance || _timer <= 0)
        {
            State = WanderState.Idle;
            Destination = null;
            _timer = RandomIdleTime();
            return null;
        }

        return Destination;
    }

    private void StartMoving(Vector3 position)
    {
        Vector3 offset = position - _home;
        float currentAngle = MathF.Atan2(offset.Z, offset.X);
        float angle = currentAngle + ((float)_random.NextDouble() - 0.5f) * MathF.PI;
        float radius = _minRadius + (float)_random.NextDouble() * (_maxRadius - _minRadius);

        var destination = new Vector3(
            _home.X + MathF.Cos(angle) * radius,
            position.Y,
            _home.Z + MathF.Sin(angle) * radius);

        Destination = destination;
        State = WanderState.Moving;

        // Give up after 1.5x the expected travel time plus a second.
        _timer = HorizontalDistance(position, destination) / _moveSpeed * 1.5f + 1f;
    }

    private float RandomIdleTime() =>
        _minIdleSeconds + (float)_random.NextDouble() * (_maxIdleSeconds - _minIdleSeconds);

    private static float HorizontalDistance(Vector3 a, Vector3 b) =>
        MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}

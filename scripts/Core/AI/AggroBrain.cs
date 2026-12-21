using System;
using System.Numerics;

namespace RpgWowlike.Core.AI;

public enum AggroState
{
    /// <summary>Not fighting: the unit does its normal idle/wander behaviour.</summary>
    Idle,

    /// <summary>Running after the target and attacking it when in range.</summary>
    Chasing,

    /// <summary>
    /// Gave up (target died or it was pulled too far) and walks back to its spawn point.
    /// Like WoW's "evade", it ignores damage and new targets until it gets there.
    /// </summary>
    Returning,
}

public enum AggroAction
{
    /// <summary>Not fighting: let the idle/wander behaviour decide.</summary>
    Wander,

    /// <summary>Walk or run towards <see cref="AggroDecision.Point"/>.</summary>
    MoveTo,

    /// <summary>Stand still facing <see cref="AggroDecision.Point"/> (the target) and attack.</summary>
    Attack,
}

/// <summary>What the unit should do this frame.</summary>
public readonly record struct AggroDecision(AggroAction Action, Vector3 Point);

/// <summary>
/// When an enemy starts and stops fighting. It starts chasing when the target comes within
/// <c>aggroRadius</c> or attacks it, stands and attacks when within <c>attackRange</c>, and
/// goes back to its spawn point when the target dies (or is unavailable) or when the chase
/// takes it more than <c>leashRadius</c> away from its spawn point.
/// Works on the ground plane: the Y coordinate is ignored.
/// </summary>
public sealed class AggroBrain
{
    /// <summary>How close to the spawn point counts as "back home".</summary>
    public const float ArriveDistance = 0.5f;

    private readonly Vector3 _spawnPoint;
    private readonly float _aggroRadius;
    private readonly float _leashRadius;
    private readonly float _attackRange;

    public AggroBrain(Vector3 spawnPoint, float aggroRadius, float leashRadius, float attackRange)
    {
        if (aggroRadius < 0f || attackRange <= 0f || leashRadius <= aggroRadius)
        {
            throw new ArgumentException("Radii must satisfy aggroRadius >= 0, attackRange > 0 and leashRadius > aggroRadius.");
        }

        _spawnPoint = spawnPoint;
        _aggroRadius = aggroRadius;
        _leashRadius = leashRadius;
        _attackRange = attackRange;
    }

    public AggroState State { get; private set; } = AggroState.Idle;

    /// <summary>While true the unit takes no damage (it is going home).</summary>
    public bool IsEvading => State == AggroState.Returning;

    /// <summary>The target hit the unit: start chasing even outside the aggro radius.</summary>
    public void OnAttacked()
    {
        if (State == AggroState.Idle)
        {
            State = AggroState.Chasing;
        }
    }

    /// <summary>Back to idle, for a fresh respawn.</summary>
    public void Reset() => State = AggroState.Idle;

    /// <param name="position">The unit's position.</param>
    /// <param name="targetPosition">The target's position, or null if there is no living target.</param>
    public AggroDecision Update(Vector3 position, Vector3? targetPosition)
    {
        if (State == AggroState.Idle && targetPosition is { } seen
            && HorizontalDistance(position, seen) <= _aggroRadius)
        {
            State = AggroState.Chasing;
        }

        if (State == AggroState.Chasing)
        {
            if (targetPosition is not { } target || HorizontalDistance(position, _spawnPoint) > _leashRadius)
            {
                State = AggroState.Returning;
            }
            else if (HorizontalDistance(position, target) <= _attackRange)
            {
                return new AggroDecision(AggroAction.Attack, target);
            }
            else
            {
                return new AggroDecision(AggroAction.MoveTo, target);
            }
        }

        if (State == AggroState.Returning)
        {
            if (HorizontalDistance(position, _spawnPoint) > ArriveDistance)
            {
                return new AggroDecision(AggroAction.MoveTo, _spawnPoint);
            }

            State = AggroState.Idle;
        }

        return new AggroDecision(AggroAction.Wander, position);
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b) =>
        MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}

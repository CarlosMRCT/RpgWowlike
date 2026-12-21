namespace RpgWowlike.Core.Combat;

/// <summary>
/// "In combat" flag: any hostile action (dealing or taking damage, attacking a target)
/// puts the unit in combat, and it leaves combat after a few quiet seconds.
/// </summary>
public sealed class CombatState
{
    public const float DefaultLeaveAfterSeconds = 5f;

    private float _quietSeconds;

    public CombatState(float leaveAfterSeconds = DefaultLeaveAfterSeconds)
    {
        LeaveAfterSeconds = leaveAfterSeconds;
        _quietSeconds = leaveAfterSeconds;
    }

    public float LeaveAfterSeconds { get; }

    public bool InCombat => _quietSeconds < LeaveAfterSeconds;

    public void MarkHostileAction() => _quietSeconds = 0f;

    public void Tick(float deltaSeconds) => _quietSeconds += deltaSeconds;

    public void Reset() => _quietSeconds = LeaveAfterSeconds;
}

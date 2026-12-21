using Godot;

namespace RpgWowlike.Game.Animation;

/// <summary>
/// Drives the shared humanoid AnimationTree (resources/animation/HumanoidAnimationTree.tres)
/// from what the body is doing: the horizontal speed blends idle, walk and run, leaving the
/// ground plays the jump/fall/land states, and the owner calls <see cref="PlayAttack"/>,
/// <see cref="PlayDeath"/> and <see cref="Revive"/>. Without a <see cref="Body"/> (an NPC that
/// never moves) it just stays idle.
/// </summary>
public partial class CharacterAnimator : AnimationTree
{
    private const string PlaybackParameter = "parameters/Locomotion/playback";
    private const string SpeedParameter = "parameters/Locomotion/Move/blend_position";
    private const string AttackRequestParameter = "parameters/Attack/request";

    private const string MoveState = "Move";
    private const string JumpStartState = "JumpStart";
    private const string FallState = "Fall";
    private const string LandState = "Land";
    private const string DeathState = "Death";

    /// <summary>The moving body whose velocity and floor contact are animated.</summary>
    [Export] public CharacterBody3D? Body { get; set; }

    /// <summary>
    /// Melee attack animation ("library/name"), for example "CombatMelee/Melee_1H_Attack_Chop".
    /// Empty or missing in the AnimationPlayer means attacks play no animation.
    /// </summary>
    [Export] public string AttackAnimation { get; set; } = "";

    /// <summary>Time off the ground before the fall animation starts (avoids flicker on small bumps).</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float FallDelaySeconds { get; set; } = 0.15f;

    /// <summary>Landing while moving faster than this skips the landing animation and keeps running.</summary>
    [Export(PropertyHint.Range, "0,5,0.1")] public float LandSkipSpeed { get; set; } = 0.5f;

    public bool CanAttack { get; private set; }

    private AnimationNodeStateMachinePlayback _playback = null!;
    private float _airTime;
    private bool _isDead;

    public override void _Ready()
    {
        _playback = (AnimationNodeStateMachinePlayback)Get(PlaybackParameter);

        // The attack slot of the tree is filled here, only if the animation really exists, so the
        // tree never points at a missing animation.
        AnimationPlayer? player = GetNodeOrNull<AnimationPlayer>(AnimPlayer);
        if (!string.IsNullOrEmpty(AttackAnimation) && player != null && player.HasAnimation(AttackAnimation)
            && TreeRoot is AnimationNodeBlendTree blendTree
            && blendTree.GetNode("AttackAnimation") is AnimationNodeAnimation attackNode)
        {
            attackNode.Animation = AttackAnimation;
            CanAttack = true;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_isDead || Body == null)
        {
            return;
        }

        Vector3 velocity = Body.Velocity;
        float speed = new Vector2(velocity.X, velocity.Z).Length();
        Set(SpeedParameter, speed);

        string state = _playback.GetCurrentNode();
        bool inAir = state == JumpStartState || state == FallState;

        if (Body.IsOnFloor())
        {
            _airTime = 0f;
            if (inAir)
            {
                _playback.Travel(speed > LandSkipSpeed ? MoveState : LandState);
            }

            return;
        }

        _airTime += (float)delta;
        if (!inAir)
        {
            bool jumped = velocity.Y > 0.1f;
            if (jumped)
            {
                _playback.Travel(JumpStartState);
            }
            else if (_airTime >= FallDelaySeconds)
            {
                _playback.Travel(FallState);
            }
        }
    }

    /// <summary>Plays one melee swing over the upper body (legs keep walking or running).</summary>
    public void PlayAttack()
    {
        if (CanAttack && !_isDead)
        {
            Set(AttackRequestParameter, (int)AnimationNodeOneShot.OneShotRequest.Fire);
        }
    }

    /// <summary>Falls down and stays lying on the ground until <see cref="Revive"/>.</summary>
    public void PlayDeath()
    {
        _isDead = true;
        Set(AttackRequestParameter, (int)AnimationNodeOneShot.OneShotRequest.Abort);
        _playback.Travel(DeathState);
    }

    /// <summary>Stands up instantly (used on respawn, while the character is hidden or teleported).</summary>
    public void Revive()
    {
        _isDead = false;
        _airTime = 0f;
        _playback.Start(MoveState);
    }
}

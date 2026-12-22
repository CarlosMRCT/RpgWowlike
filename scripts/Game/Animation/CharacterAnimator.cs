using System.Collections.Generic;
using Godot;

namespace RpgWowlike.Game.Animation;

/// <summary>
/// Drives the shared humanoid AnimationTree (resources/animation/HumanoidAnimationTree.tres)
/// from what the body is doing: the body's velocity, seen from its own facing, blends idle,
/// walk, run, walking backwards and strafing; leaving the ground plays the jump/fall/land
/// states. The owner calls <see cref="PlayAttack"/>, <see cref="PlayAction"/>,
/// <see cref="PlayHit"/>, <see cref="PlayDeath"/>, <see cref="Revive"/> and <see cref="PlaySpawn"/>.
/// Without a <see cref="Body"/> (an NPC that never moves) it just stays idle.
/// Animation names are "library/name", for example "CombatMelee/Melee_1H_Attack_Chop"; a
/// name missing from the AnimationPlayer is ignored, so a typo never breaks the tree.
/// </summary>
public partial class CharacterAnimator : AnimationTree
{
    private const string PlaybackParameter = "parameters/Locomotion/playback";
    private const string MoveParameter = "parameters/Locomotion/Move/blend_position";
    private const string HitRequestParameter = "parameters/Hit/request";
    private const string ActionRequestParameter = "parameters/Action/request";

    private const string MoveState = "Move";
    private const string JumpStartState = "JumpStart";
    private const string FallState = "Fall";
    private const string LandState = "Land";
    private const string DeathState = "Death";
    private const string SpawnState = "Spawn";

    // Order of the points in the Move blend space of the .tres.
    private const int IdlePoint = 0;
    private const int WalkPoint = 1;

    /// <summary>The moving body whose velocity and floor contact are animated.</summary>
    [Export] public CharacterBody3D? Body { get; set; }

    /// <summary>Auto attack swing. Empty means attacks play no animation.</summary>
    [Export] public string AttackAnimation { get; set; } = "";

    /// <summary>Flinch played over the upper body when hit. Empty: no reaction.</summary>
    [Export] public string HitAnimation { get; set; } = "General/Hit_A";

    /// <summary>Replaces the default idle (skeletons have their own hunched idle).</summary>
    [Export] public string IdleAnimation { get; set; } = "";

    /// <summary>Replaces the default walk.</summary>
    [Export] public string WalkAnimation { get; set; } = "";

    /// <summary>Replaces the default death.</summary>
    [Export] public string DeathAnimation { get; set; } = "";

    /// <summary>Played on <see cref="PlaySpawn"/> (skeletons climbing out of the ground). Empty: none.</summary>
    [Export] public string SpawnAnimation { get; set; } = "";

    /// <summary>Time off the ground before the fall animation starts (avoids flicker on small bumps).</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float FallDelaySeconds { get; set; } = 0.15f;

    /// <summary>Landing while moving faster than this skips the landing animation and keeps running.</summary>
    [Export(PropertyHint.Range, "0,5,0.1")] public float LandSkipSpeed { get; set; } = 0.5f;

    /// <summary>True while the spawn animation plays: the owner should not move yet.</summary>
    public bool IsSpawning => _spawnTimeLeft > 0f;

    private AnimationPlayer? _player;
    private AnimationNodeStateMachinePlayback _playback = null!;
    private AnimationNodeAnimation? _actionNode;
    private float _airTime;
    private float _spawnTimeLeft;
    private bool _isDead;

    public override void _Ready()
    {
        // The tree resource is shared by every character. Each one gets its own copy, so the
        // animations chosen below (attack, idle, abilities) never leak between characters.
        if (TreeRoot is AnimationNodeBlendTree shared)
        {
            TreeRoot = (AnimationNodeBlendTree)shared.Duplicate(true);
        }

        _player = GetNodeOrNull<AnimationPlayer>(AnimPlayer);
        _playback = (AnimationNodeStateMachinePlayback)Get(PlaybackParameter);

        if (TreeRoot is not AnimationNodeBlendTree blendTree)
        {
            return;
        }

        _actionNode = blendTree.GetNode("ActionAnimation") as AnimationNodeAnimation;
        SetAnimation(blendTree.GetNode("HitAnimation") as AnimationNodeAnimation, HitAnimation);

        if (blendTree.GetNode("Locomotion") is AnimationNodeStateMachine locomotion)
        {
            if (locomotion.GetNode(MoveState) is AnimationNodeBlendSpace2D move)
            {
                SetAnimation(move.GetBlendPointNode(IdlePoint) as AnimationNodeAnimation, IdleAnimation);
                SetAnimation(move.GetBlendPointNode(WalkPoint) as AnimationNodeAnimation, WalkAnimation);
                LoopBlendSpace(move);
            }

            SetAnimation(locomotion.GetNode(DeathState) as AnimationNodeAnimation, DeathAnimation);
            SetAnimation(locomotion.GetNode(SpawnState) as AnimationNodeAnimation, SpawnAnimation);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_spawnTimeLeft > 0f)
        {
            _spawnTimeLeft -= (float)delta;
        }

        if (_isDead || Body == null)
        {
            return;
        }

        // Velocity in the body's own axes: x to its right, y forward (Godot's forward is -Z).
        Vector3 local = Body.GlobalBasis.Inverse() * Body.Velocity;
        var move = new Vector2(local.X, -local.Z);
        Set(MoveParameter, move);

        float speed = move.Length();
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
        if (!inAir && state != SpawnState)
        {
            bool jumped = Body.Velocity.Y > 0.1f;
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

    /// <summary>Plays one auto attack swing over the upper body (legs keep walking or running).</summary>
    public void PlayAttack() => PlayAction(AttackAnimation);

    /// <summary>
    /// Plays <paramref name="animation"/> once over the upper body, cutting any swing in
    /// progress (abilities use this). Returns false if the animation does not exist.
    /// </summary>
    public bool PlayAction(string animation)
    {
        if (_isDead || _actionNode == null || !Exists(animation))
        {
            return false;
        }

        _actionNode.Animation = animation;
        Set(ActionRequestParameter, (int)AnimationNodeOneShot.OneShotRequest.Fire);
        return true;
    }

    /// <summary>Flinches when taking damage, unless a swing or ability is playing.</summary>
    public void PlayHit()
    {
        if (_isDead || !Exists(HitAnimation) || (bool)Get("parameters/Action/active"))
        {
            return;
        }

        Set(HitRequestParameter, (int)AnimationNodeOneShot.OneShotRequest.Fire);
    }

    /// <summary>Falls down and stays lying on the ground until <see cref="Revive"/>.</summary>
    public void PlayDeath()
    {
        _isDead = true;
        _spawnTimeLeft = 0f;
        Set(ActionRequestParameter, (int)AnimationNodeOneShot.OneShotRequest.Abort);
        Set(HitRequestParameter, (int)AnimationNodeOneShot.OneShotRequest.Abort);
        _playback.Travel(DeathState);
    }

    /// <summary>Stands up instantly (used on respawn, while the character is hidden or teleported).</summary>
    public void Revive()
    {
        _isDead = false;
        _airTime = 0f;
        _playback.Start(MoveState);
    }

    /// <summary>
    /// Revives playing <see cref="SpawnAnimation"/> first (rising from the ground), then moves on
    /// to the normal locomotion by itself. Without a spawn animation it is the same as <see cref="Revive"/>.
    /// </summary>
    public void PlaySpawn()
    {
        Revive();
        if (!Exists(SpawnAnimation))
        {
            return;
        }

        _spawnTimeLeft = (float)_player!.GetAnimation(SpawnAnimation).Length;
        _playback.Start(SpawnState);
    }

    private bool Exists(string animation) =>
        !string.IsNullOrEmpty(animation) && _player != null && _player.HasAnimation(animation);

    private void SetAnimation(AnimationNodeAnimation? node, string animation)
    {
        if (node != null && Exists(animation))
        {
            node.Animation = animation;
        }
    }

    /// <summary>
    /// Locomotion clips must loop. Some packs import them without the loop flag, so it is set
    /// here on the clip itself (the same clip loops for every character, which is what we want).
    /// </summary>
    private void LoopBlendSpace(AnimationNodeBlendSpace2D move)
    {
        var seen = new HashSet<string>();
        for (int i = 0; i < move.GetBlendPointCount(); i++)
        {
            if (move.GetBlendPointNode(i) is AnimationNodeAnimation node
                && seen.Add(node.Animation) && Exists(node.Animation))
            {
                _player!.GetAnimation(node.Animation).LoopMode = Godot.Animation.LoopModeEnum.Linear;
            }
        }
    }
}

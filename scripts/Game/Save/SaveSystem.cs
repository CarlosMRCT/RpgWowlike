using System;
using System.Linq;
using Godot;
using RpgWowlike.Core.Quests;
using RpgWowlike.Core.Save;
using RpgWowlike.Game.Combat;
using RpgWowlike.Game.Quests;

namespace RpgWowlike.Game.Save;

/// <summary>
/// Lives in the village. Writes the current game to the save slot and, when the game was
/// started with "Continuar", puts everything back where the save left it.
/// </summary>
public partial class SaveSystem : Node
{
    [Export] public PlayerCombat Player { get; set; } = null!;

    [Export] public QuestLog QuestLog { get; set; } = null!;

    public override void _Ready()
    {
        SaveData? pending = GameSession.PendingLoad;
        GameSession.PendingLoad = null;
        if (pending != null)
        {
            // Deferred: wait until every node in the village has run its own _Ready.
            Callable.From(() => Apply(pending)).CallDeferred();
        }
    }

    /// <summary>Null when saving is allowed now, otherwise why not (shown in the menu).</summary>
    public string? WhyCannotSave() => SaveRules.WhyCannotSave(!Player.IsAlive, Player.CombatState.InCombat);

    /// <summary>Saves to the slot. Returns the message to show ("Jogo salvo." or the reason it failed).</summary>
    public string Save()
    {
        string? reason = WhyCannotSave();
        if (reason != null)
        {
            return reason;
        }

        try
        {
            GameSession.SaveFile.Write(Capture());
            return "Jogo salvo.";
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Save failed: {exception.Message}");
            return "Não foi possível salvar o jogo.";
        }
    }

    private SaveData Capture()
    {
        Node3D body = Player.Body;
        var data = new SaveData
        {
            SavedAtUtc = DateTime.UtcNow,
            Player = new PlayerSave
            {
                X = body.GlobalPosition.X,
                Y = body.GlobalPosition.Y,
                Z = body.GlobalPosition.Z,
                Yaw = body.GlobalRotation.Y,
                Health = Player.Health.Current,
                Resource = Player.Resource.Current,
                Level = Player.Experience.Level,
                Experience = Player.Experience.Xp,
            },
        };

        foreach (Quest quest in QuestGivers().Select(giver => giver.Quest))
        {
            if (quest.State != QuestState.Available)
            {
                data.Quests.Add(new QuestSave { Id = quest.Id, State = quest.State, Kills = quest.Objective.Count });
            }
        }

        return data;
    }

    private void Apply(SaveData data)
    {
        PlayerSave player = data.Player;
        Player.LoadState(new Vector3(player.X, player.Y, player.Z), player.Yaw, player.Level, player.Experience, player.Health, player.Resource);

        foreach (QuestGiver giver in QuestGivers())
        {
            QuestSave? saved = data.Quests.FirstOrDefault(q => q.Id == giver.Quest.Id);
            if (saved == null)
            {
                continue;
            }

            // Restore before adding to the log, so loading does not announce "Missão aceita".
            giver.Quest.Restore(saved.State, saved.Kills);
            if (giver.Quest.State != QuestState.Available)
            {
                QuestLog.Add(giver.Quest);
            }
        }
    }

    private System.Collections.Generic.IEnumerable<QuestGiver> QuestGivers() =>
        GetTree().GetNodesInGroup(QuestGiver.Group).OfType<QuestGiver>();
}

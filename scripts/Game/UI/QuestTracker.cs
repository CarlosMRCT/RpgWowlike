using Godot;
using RpgWowlike.Core.Quests;
using RpgWowlike.Game.Quests;

namespace RpgWowlike.Game.UI;

/// <summary>List of active quests in the corner of the screen ("Esqueletos na vila: 3/5"). Hidden when there is none.</summary>
public partial class QuestTracker : VBoxContainer
{
    [Export] public QuestLog QuestLog { get; set; } = null!;

    private VBoxContainer _lines = null!;

    public override void _Ready()
    {
        _lines = GetNode<VBoxContainer>("Lines");
        QuestLog.Changed += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        foreach (Node child in _lines.GetChildren())
        {
            _lines.RemoveChild(child);
            child.QueueFree();
        }

        int shown = 0;
        foreach (Quest quest in QuestLog.Quests)
        {
            if (!quest.IsActive)
            {
                continue;
            }

            bool ready = quest.State == QuestState.ReadyToTurnIn;
            var line = new Label
            {
                Text = QuestText.TrackerLine(quest),
                HorizontalAlignment = HorizontalAlignment.Right,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            line.AddThemeColorOverride("font_color", ready ? new Color(0.4f, 1f, 0.4f) : Colors.White);
            line.AddThemeColorOverride("font_outline_color", Colors.Black);
            line.AddThemeConstantOverride("outline_size", 5);
            line.AddThemeFontSizeOverride("font_size", 18);
            _lines.AddChild(line);
            shown++;
        }

        Visible = shown > 0;
    }
}

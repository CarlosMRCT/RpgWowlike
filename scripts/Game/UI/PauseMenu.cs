using Godot;
using RpgWowlike.Game.Save;

namespace RpgWowlike.Game.UI;

/// <summary>
/// In-game menu opened with Esc (when there is no target to clear). It pauses the game:
/// while the scene tree is paused only nodes set to "Always" (this menu) keep running.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    [Export] public SaveSystem SaveSystem { get; set; } = null!;

    /// <summary>How long "Jogo salvo." stays under the buttons, in seconds.</summary>
    [Export] public float StatusSeconds { get; set; } = 3f;

    public bool IsOpen => Visible;

    private Label _status = null!;
    private Button _resume = null!;
    private SceneTreeTimer? _statusTimer;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _status = GetNode<Label>("%Status");
        _resume = GetNode<Button>("%ResumeButton");

        _resume.Pressed += Close;
        GetNode<Button>("%SaveButton").Pressed += OnSave;
        GetNode<Button>("%TitleButton").Pressed += OnBackToTitle;
        GetNode<Button>("%QuitButton").Pressed += () => GetTree().Quit();

        Visible = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Dialogs and the target get Esc first; it only reaches here when nothing else used it.
        // (Unhandled input visits the last nodes of the tree first, so this menu sits above
        // the Player in Village.tscn to let the targeting clear the target before us.)
        if (!@event.IsActionPressed("cancel"))
        {
            return;
        }

        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }

        GetViewport().SetInputAsHandled();
    }

    public void Open()
    {
        _status.Text = "";
        Visible = true;
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _resume.GrabFocus();
    }

    public void Close()
    {
        Visible = false;
        GetTree().Paused = false;
    }

    private void OnSave()
    {
        ShowStatus(SaveSystem.Save());
    }

    private void OnBackToTitle()
    {
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile(GameSession.TitleScene);
    }

    private void ShowStatus(string text)
    {
        _status.Text = text;
        // processAlways: the timer must run while the game is paused.
        _statusTimer = GetTree().CreateTimer(StatusSeconds, processAlways: true);
        SceneTreeTimer timer = _statusTimer;
        timer.Timeout += () =>
        {
            if (_statusTimer == timer)
            {
                _status.Text = "";
            }
        };
    }
}

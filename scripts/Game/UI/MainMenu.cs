using Godot;
using RpgWowlike.Core.Save;
using RpgWowlike.Game.Save;

namespace RpgWowlike.Game.UI;

/// <summary>
/// Title screen: "Continuar" loads the save slot (greyed out when there is none),
/// "Novo jogo" starts fresh and "Sair" closes the game.
/// </summary>
public partial class MainMenu : Control
{
    private Button _continue = null!;
    private Label _saveInfo = null!;
    private SaveData? _save;

    public override void _Ready()
    {
        _continue = GetNode<Button>("%ContinueButton");
        _saveInfo = GetNode<Label>("%SaveInfo");
        Button newGame = GetNode<Button>("%NewGameButton");
        Button quit = GetNode<Button>("%QuitButton");

        _continue.Pressed += OnContinue;
        newGame.Pressed += OnNewGame;
        quit.Pressed += () => GetTree().Quit();

        // The pause menu may have sent us here with the game still paused.
        GetTree().Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;

        SaveFile file = GameSession.SaveFile;
        _save = file.TryRead();
        _continue.Disabled = _save == null;
        _saveInfo.Text = _save != null
            ? $"Salvo em {_save.SavedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}"
            : file.Exists ? "O jogo salvo não pôde ser lido." : "Nenhum jogo salvo.";

        (_save != null ? _continue : newGame).GrabFocus();
    }

    private void OnContinue()
    {
        if (_save == null)
        {
            return;
        }

        GameSession.PendingLoad = _save;
        GetTree().ChangeSceneToFile(GameSession.WorldScene);
    }

    private void OnNewGame()
    {
        GameSession.PendingLoad = null;
        GetTree().ChangeSceneToFile(GameSession.WorldScene);
    }
}

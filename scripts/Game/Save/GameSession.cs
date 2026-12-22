using Godot;
using RpgWowlike.Core.Save;

namespace RpgWowlike.Game.Save;

/// <summary>
/// What survives a scene change: the title screen puts the save to load here and the
/// village picks it up when it starts. A static class is enough because the game has a
/// single session at a time.
/// </summary>
public static class GameSession
{
    /// <summary>
    /// Godot's per-user data folder. On Windows it is
    /// %APPDATA%\Godot\app_userdata\RPG 3D\save.json.
    /// </summary>
    public const string SavePath = "user://save.json";

    public const string TitleScene = "res://scenes/MainMenu.tscn";

    public const string WorldScene = "res://scenes/Village.tscn";

    /// <summary>The save the village should load when it starts; null for a new game.</summary>
    public static SaveData? PendingLoad { get; set; }

    public static SaveFile SaveFile => new(ProjectSettings.GlobalizePath(SavePath));
}

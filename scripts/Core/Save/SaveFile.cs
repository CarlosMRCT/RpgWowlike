using System;
using System.IO;

namespace RpgWowlike.Core.Save;

/// <summary>The single save slot: one JSON file on disk.</summary>
public sealed class SaveFile
{
    public SaveFile(string path)
    {
        Path = path;
    }

    /// <summary>Full path of the file.</summary>
    public string Path { get; }

    public bool Exists => File.Exists(Path);

    /// <summary>
    /// Writes the save. It goes to a temporary file first and then replaces the old one,
    /// so closing the game halfway through never leaves a broken save behind.
    /// </summary>
    public void Write(SaveData data)
    {
        string? folder = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string temporary = Path + ".tmp";
        File.WriteAllText(temporary, SaveSerializer.ToJson(data));
        File.Move(temporary, Path, overwrite: true);
    }

    /// <summary>The saved game, or null when there is none or it cannot be read.</summary>
    public SaveData? TryRead()
    {
        try
        {
            return Exists ? SaveSerializer.FromJson(File.ReadAllText(Path)) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

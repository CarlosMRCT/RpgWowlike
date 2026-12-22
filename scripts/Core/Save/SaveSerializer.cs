using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RpgWowlike.Core.Save;

/// <summary>Turns <see cref="SaveData"/> into readable JSON and back.</summary>
public static class SaveSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        // Enums as words ("InProgress"), so the file is readable and survives reordering the enum.
        Converters = { new JsonStringEnumConverter() },
    };

    public static string ToJson(SaveData data) => JsonSerializer.Serialize(data, Options);

    /// <summary>
    /// Reads a save. Returns null when the text is not a valid save or comes from a newer
    /// version of the game, so the caller can treat it as "no save" instead of crashing.
    /// </summary>
    public static SaveData? FromJson(string json)
    {
        SaveData? data;
        try
        {
            data = JsonSerializer.Deserialize<SaveData>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }

        if (data == null || data.Version < 1 || data.Version > SaveData.CurrentVersion)
        {
            return null;
        }

        // A file with "Player": null or no "Quests" still loads, with defaults.
        data.Player ??= new PlayerSave();
        data.Quests ??= new List<QuestSave>();
        data.Quests.RemoveAll(quest => quest == null || string.IsNullOrWhiteSpace(quest.Id));
        return data;
    }
}

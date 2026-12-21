using Godot;

namespace RpgWowlike.Game.Interaction;

/// <summary>Something the player can use with E when close enough (an NPC today; a door or chest later).</summary>
public interface IInteractable
{
    /// <summary>Group that every interactable node joins, so the player can find them.</summary>
    public const string Group = "interactables";

    /// <summary>Where the distance is measured from.</summary>
    Vector3 InteractPosition { get; }

    /// <summary>Hint shown when in range, e.g. "Falar com Anselmo".</summary>
    string InteractPrompt { get; }

    void Interact(PlayerInteraction player);
}

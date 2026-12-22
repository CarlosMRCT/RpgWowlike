namespace RpgWowlike.Core.Save;

/// <summary>When the player may save.</summary>
public static class SaveRules
{
    /// <summary>
    /// Null when saving is allowed, otherwise the reason shown to the player. Not while dead
    /// (the save would load a dead hero) and not in combat (loading would drop the fight).
    /// </summary>
    public static string? WhyCannotSave(bool isDead, bool inCombat)
    {
        if (isDead)
        {
            return "Não é possível salvar enquanto estiver morto.";
        }

        if (inCombat)
        {
            return "Não é possível salvar em combate.";
        }

        return null;
    }
}

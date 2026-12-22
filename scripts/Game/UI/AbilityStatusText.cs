using RpgWowlike.Core.Abilities;

namespace RpgWowlike.Game.UI;

/// <summary>The red error text shown when an ability cannot be used.</summary>
public static class AbilityStatusText
{
    public static string For(AbilityStatus status, string resourceName) => status switch
    {
        AbilityStatus.NotLearned => "Você ainda não aprendeu essa habilidade.",
        AbilityStatus.OnCooldown => "A habilidade ainda não está pronta.",
        AbilityStatus.OnGlobalCooldown => "Ainda não está pronta.",
        AbilityStatus.AlreadyActive => "Já está ativa.",
        AbilityStatus.NoTarget => "Você não tem um alvo.",
        AbilityStatus.TooClose => "Alvo perto demais.",
        AbilityStatus.OutOfRange => "Fora de alcance.",
        AbilityStatus.NotEnoughResource => $"{resourceName} insuficiente.",
        _ => "",
    };
}

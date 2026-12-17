namespace Eras.Core.Combat;

/// <summary>Como a luta está: em curso, inimigo limpo (ninguém morre no Eras) ou jogador caído (a Margarida puxa de volta).</summary>
public enum CombatOutcome
{
    Ongoing,
    Cleansed,
    Fallen
}

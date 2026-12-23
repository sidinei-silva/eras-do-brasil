namespace Eras.Core.Combat;

/// <summary>
/// Como o simulador joga pelo tocado. Reckless: só chega e golpeia. Fixed: golpeia e defende sempre. Reader: lê a
/// intenção (sai da linha do bote e do meio de dois inimigos, defende do ataque) e usa as habilidades que tiver.
/// </summary>
public enum FightPolicy
{
    Reckless,
    Fixed,
    Reader
}

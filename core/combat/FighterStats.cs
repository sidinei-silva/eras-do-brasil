namespace Eras.Core.Combat;

/// <summary>Os números de quem luta: vida, Defesa, bônus de acerto, dano, ações por turno, peso (o custo de trocar
/// de posição) e alcance do golpe.</summary>
public sealed record FighterStats(string Id, string Name, int MaxHp, int Defense, int AttackBonus, DiceExpr Damage,
    int Actions, int Weight, Reach Reach);

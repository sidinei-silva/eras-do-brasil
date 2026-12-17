namespace Eras.Core.Combat;

/// <summary>Os números de quem luta: vida, Defesa, bônus de acerto, dano, ações por turno, casas por ação e alcance.</summary>
public sealed record FighterStats(string Id, string Name, int MaxHp, int Defense, int AttackBonus, DiceExpr Damage,
    int Actions, int Move, int Range);

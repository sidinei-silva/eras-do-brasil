using System.Collections.Immutable;
using Eras.Core.Skills;

namespace Eras.Core.Combat;

/// <summary>
/// Os números de quem luta. Range: até quantas casas o golpe chega (1 perto, 2 lança, 6 longe). Weight: o peso do
/// equipamento, que define as casas por ação. Opportunity: tem ataque de oportunidade. Pursue: a 1ª casa que anda no turno
/// é grátis. Curls: se enrosca uma vez, com metade da vida. Pounce: o dano do bote (null: não tem).
/// ForcaBruta já está somada em AttackBonus e Damage; fica à parte porque também soma no dano das habilidades.
/// </summary>
public sealed record FighterStats(string Id, string Name, int MaxHp, int Defense, int AttackBonus, DiceExpr Damage,
    int Actions, int Weight, int Range, bool Opportunity = false, bool Pursue = false, bool Curls = false, DiceExpr? Pounce = null)
{
    public const int MeleeMaxRange = 2;

    public int ForcaBruta { get; init; }

    public ImmutableArray<Skill> Skills { get; init; } = [];

    public bool IsMelee => Range <= MeleeMaxRange;
}

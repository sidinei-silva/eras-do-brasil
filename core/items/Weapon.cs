using Eras.Core.Combat;

namespace Eras.Core.Items;

/// <summary>
/// Uma arma: o golpe (dano, alcance, custo em ações) e os atributos que ela dá. No Eras não há classe nem nível:
/// "você é o que veste".
/// </summary>
public sealed record Weapon(string Id, string Name, DiceExpr Damage, int Range, int AttackCost, int ForcaBruta, int ItemBonus);

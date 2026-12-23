using Eras.Core.Combat;

namespace Eras.Core.Items;

/// <summary>
/// Uma arma: o golpe (dano, alcance em casas, custo em ações) e os atributos que ela dá. Atributo só vem do
/// equipamento: não há nível de personagem.
/// </summary>
public sealed record Weapon(string Id, string Name, DiceExpr Damage, int Range, int AttackCost, int ForcaBruta, int ItemBonus);

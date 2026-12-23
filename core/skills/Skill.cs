using Eras.Core.Combat;

namespace Eras.Core.Skills;

/// <summary>
/// Uma habilidade (data/skills.json). É do ancestral, ocupa um dos 3 espaços e abre num tier: cada tier traz opção nova, e
/// na luta entra uma por espaço. Damage é o dado sem a Força Bruta. Push: quantas casas empurra se acertar.
/// </summary>
public sealed record Skill(string Id, string Name, string Ancestral, int Slot, int Tier, int Cost, SkillKind Kind,
    int AttackBonus, DiceExpr Damage, int Push);

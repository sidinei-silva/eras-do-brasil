using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Eras.Core.Combat;

namespace Eras.Core.Skills;

/// <summary>Todas as habilidades do jogo e o que cada tier abre.</summary>
public sealed class SkillBook(IEnumerable<Skill> skills)
{
    private readonly ImmutableArray<Skill> _all = [.. skills.OrderBy(s => s.Slot).ThenBy(s => s.Tier)];

    public static SkillBook FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return new SkillBook([.. doc.RootElement.EnumerateArray().Select(e => new Skill(Text(e, "Id"), Text(e, "Name"), Text(e, "Ancestral"),
            Number(e, "Slot"), Number(e, "Tier"), Number(e, "Cost"), Enum.Parse<SkillKind>(Text(e, "Kind")), Number(e, "AttackBonus"),
            DiceExpr.Parse(Text(e, "Damage")), Number(e, "Push")))]);
    }

    /// <summary>As opções que esse ancestral já abriu até o tier, em ordem de espaço.</summary>
    public ImmutableArray<Skill> Unlocked(string ancestral, int tier) => [.. _all.Where(s => s.Ancestral == ancestral && s.Tier <= tier)];

    /// <summary>Uma por espaço: a primeira opção aberta. No tier 1 é a única.</summary>
    public ImmutableArray<Skill> Default(string ancestral, int tier) =>
        [.. Unlocked(ancestral, tier).GroupBy(s => s.Slot).Select(g => g.First())];

    private static string Text(JsonElement e, string name) => e.GetProperty(name).GetString()!;

    private static int Number(JsonElement e, string name) => e.GetProperty(name).GetInt32();
}

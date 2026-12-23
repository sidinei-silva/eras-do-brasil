using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Eras.Core.Content;
using Eras.Core.Dice;
using Eras.Core.Skills;

namespace Eras.Core.Combat;

/// <summary>
/// Combate em grade, um Pathfinder 2e modificado (decision:grade_no_combate). Turno por lado; o jogador tem 3 ações:
/// andar (casas pelo peso; andar 1 casa é o Passo, que não provoca), golpear (no máximo 2 por turno, o 2º com −5),
/// defender (Defesa +2 até o próximo turno dele) e encerrar. Golpe: d20 + acerto contra Defesa; o crítico dobra o dano total.
/// Habilidade custa 1 a 3 ações; a de ataque conta como golpe.
/// Flanco, cobertura, tiro colado e ataque de oportunidade entram na conta. Cada inimigo mostra a intenção e a cumpre.
/// </summary>
public static class CombatRules
{
    public static CombatState Start(Rules rules, Field field, FighterStats player, GridPos playerPos,
        IEnumerable<(FighterStats stats, GridPos pos)> enemies, ulong seed)
    {
        var s = new CombatState(rules, field, Fighter.Fresh(player, playerPos),
            [.. enemies.Select(e => Fighter.Fresh(e.stats, e.pos))], rules.PlayerActions, 0, new Rng(seed, 0), 1, true, CombatOutcome.Ongoing);
        return WithIntents(s);
    }

    public static string IntentText(Fighter e) => (e.Marked.IsEmpty ? "vai " : "vai dar o bote e ") + e.Intent switch
    {
        Intent.Strike => "atacar",
        Intent.Surround => "cercar",
        Intent.Shoot => "atirar",
        Intent.Pounce => "armar o bote",
        Intent.Curl => "se enroscar",
        _ => "chegar perto"
    };

    /// <summary>Casas por ação de andar, pelo peso do equipamento.</summary>
    public static int Speed(Rules rules, FighterStats f) =>
        f.Weight >= rules.HeavyWeight ? rules.MoveHeavy : f.Weight > rules.LightMaxWeight ? rules.MoveMedium : rules.MoveLight;

    /// <summary>As casas aonde o jogador chega com 1 ação, com quantas casas anda.</summary>
    public static Dictionary<GridPos, int> Reachable(CombatState s) =>
        s.Field.Reachable(s.Player.Pos, Speed(s.Rules, s.Player.Stats), s.Occupied());

    /// <summary>
    /// A Defesa do lutador contra este golpe. Defender e cobertura são do mesmo tipo de bônus: vale o maior. Flanco (dois
    /// inimigos de perto colados em lados opostos) tira 2.
    /// </summary>
    public static int DefenseAgainst(CombatState s, int victim, int attacker)
    {
        var (v, a) = (Get(s, victim), Get(s, attacker));
        int bonus = v.Defending ? s.Rules.DefendBonus : 0;
        if (!a.Stats.IsMelee && s.Field.HasCover(a.Pos, v.Pos))
            bonus = Math.Max(bonus, s.Rules.CoverBonus);
        return v.Stats.Defense + bonus - (victim == 0 && IsFlanked(s) ? s.Rules.FlankPenalty : 0);
    }

    /// <summary>O jogador está entre dois inimigos de perto, em lados opostos?</summary>
    public static bool IsFlanked(CombatState s)
    {
        var p = s.Player.Pos;
        var near = s.Enemies.Where(e => e.Up && e.Stats.IsMelee && e.Pos.DistanceTo(p) == 1).Select(e => e.Pos).ToHashSet();
        return near.Any(c => near.Contains(new GridPos(2 * p.X - c.X, 2 * p.Y - c.Y)));
    }

    /// <summary>As casas onde o jogador pode começar, de graça, antes da 1ª ação.</summary>
    public static IEnumerable<GridPos> StartCells(CombatState s)
    {
        if (!s.Setup)
            yield break;
        var occupied = s.Occupied();
        for (int x = s.Rules.StartFirstColumn; x <= s.Rules.StartLastColumn; x++)
            for (int y = 0; y < s.Field.Height; y++)
                if (new GridPos(x, y) is var c && !occupied.Contains(c) && !s.Field.Obstacles.Contains(c))
                    yield return c;
    }

    public static CombatStep Place(CombatState s, GridPos at)
    {
        if (!StartCells(s).Contains(at))
            return Fail(s, "Não dá para começar aí.");
        var n = WithIntents(s with { Player = s.Player with { Pos = at } });
        return new CombatStep(n, true, [new CombatEvent("Você escolheu onde começar.", 0, To: at)]);
    }

    public static CombatStep Move(CombatState s, GridPos to)
    {
        if (Refuse(s, 1) is { } no)
            return no;
        if (!Reachable(s).TryGetValue(to, out int steps))
            return Fail(s, "Não dá para andar até lá.");
        var t = Spend(s, 1);
        t.Walk(0, to, steps);
        return t.Done();
    }

    /// <summary>Golpeia o inimigo de índice <paramref name="target"/> (0 é o primeiro).</summary>
    public static CombatStep Attack(CombatState s, int target = 0)
    {
        if (Refuse(s, 1) is { } no)
            return no;
        if (s.AttacksThisTurn >= s.Rules.MaxAttacksPerTurn)
            return Fail(s, $"Só {s.Rules.MaxAttacksPerTurn} golpes por turno.");
        if (target < 0 || target >= s.Enemies.Length || !s.Enemies[target].Up)
            return Fail(s, "Escolha um inimigo.");
        if (s.Player.Pos.DistanceTo(s.Enemies[target].Pos) > s.Player.Stats.Range)
            return Fail(s, "Longe demais para golpear.");
        var t = Spend(s, 1);
        t.State = t.State with { AttacksThisTurn = s.AttacksThisTurn + 1 };
        t.Strike(0, target + 1, s.AttacksThisTurn, s.Player.Stats.IsMelee ? "golpeia" : "atira");
        return t.Done();
    }

    /// <summary>Usa a habilidade do espaço <paramref name="index"/> (0 é o primeiro). O alvo só importa na de ataque.</summary>
    public static CombatStep UseSkill(CombatState s, int index, int target = 0)
    {
        if (index < 0 || index >= s.Player.Stats.Skills.Length)
            return Fail(s, "Sem habilidade nesse espaço.");
        var skill = s.Player.Stats.Skills[index];
        if (Refuse(s, skill.Cost) is { } no)
            return no;
        if (skill.Kind == SkillKind.Counter)
        {
            if (s.Player.Counter != null)
                return Fail(s, "O contra-ataque já está preparado.");
            var c = Spend(s, skill.Cost);
            c[0] = c[0] with { Counter = skill };
            c.Say(new CombatEvent("Contra-ataque preparado até o próximo turno.", 0));
            return c.Done();
        }
        if (s.AttacksThisTurn >= s.Rules.MaxAttacksPerTurn)
            return Fail(s, $"Só {s.Rules.MaxAttacksPerTurn} golpes por turno.");
        if (target < 0 || target >= s.Enemies.Length || !s.Enemies[target].Up)
            return Fail(s, "Escolha um inimigo.");
        if (s.Player.Pos.DistanceTo(s.Enemies[target].Pos) > s.Player.Stats.Range)
            return Fail(s, "Longe demais.");
        var t = Spend(s, skill.Cost);
        t.State = t.State with { AttacksThisTurn = s.AttacksThisTurn + 1 };
        t.Strike(0, target + 1, s.AttacksThisTurn, $"usa {skill.Name}", skill: skill);
        return t.Done();
    }

    public static CombatStep Defend(CombatState s)
    {
        if (Refuse(s, 1) is { } no)
            return no;
        if (s.Player.Defending)
            return Fail(s, "Já está defendendo.");
        var t = Spend(s, 1);
        t[0] = t[0] with { Defending = true };
        t.Say(new CombatEvent($"Defendendo: Defesa +{s.Rules.DefendBonus} até o próximo turno.", 0));
        return t.Done();
    }

    /// <summary>Encerra o turno do jogador: cada inimigo age inteiro, na ordem, e volta a vez com as novas intenções.</summary>
    public static CombatStep EndTurn(CombatState s)
    {
        if (s.Outcome != CombatOutcome.Ongoing)
            return Fail(s, "A luta acabou.");
        var t = new CombatTurn(s with { Setup = false });
        for (int i = 1; i <= s.Enemies.Length && t.State.Outcome == CombatOutcome.Ongoing; i++)
            if (t[i].Up)
                EnemyTurn.Play(t, i);
        if (t.State.Outcome != CombatOutcome.Ongoing)
            return t.Done();
        t.State = WithIntents(t.State with
        {
            Player = t.State.Player with { Defending = false, ReactionUsed = false, Counter = null },
            ActionsLeft = s.Rules.PlayerActions, AttacksThisTurn = 0, Round = s.Round + 1
        });
        foreach (var e in t.State.Enemies.Where(e => e.Up))
            t.Say(new CombatEvent($"{e.Stats.Name} {IntentText(e)}."));
        return t.Done();
    }

    private static CombatState WithIntents(CombatState s)
    {
        for (int i = 1; i <= s.Enemies.Length; i++)
            if (s.Enemies[i - 1].Up)
                s = s with { Enemies = s.Enemies.SetItem(i - 1, s.Enemies[i - 1] with { Intent = EnemyTurn.Choose(s, i) }) };
        return s;
    }

    private static Fighter Get(CombatState s, int i) => i == 0 ? s.Player : s.Enemies[i - 1];

    private static CombatTurn Spend(CombatState s, int cost) => new(s with { ActionsLeft = s.ActionsLeft - cost, Setup = false });

    private static CombatStep? Refuse(CombatState s, int cost)
    {
        if (s.Outcome != CombatOutcome.Ongoing)
            return Fail(s, "A luta acabou.");
        return s.ActionsLeft < cost ? Fail(s, s.ActionsLeft == 0 ? "Sem ações neste turno." : $"Precisa de {cost} ações.") : null;
    }

    private static CombatStep Fail(CombatState s, string line) => new(s, false, [new CombatEvent(line)]);
}

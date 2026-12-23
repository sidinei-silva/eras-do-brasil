using System;
using System.Collections.Generic;
using System.Linq;
using Eras.Core.Skills;

namespace Eras.Core.Combat;

/// <summary>
/// Roda muitas lutas com sementes seguidas, para o balanceamento (testes com Trait "Balanceamento") e para o risco
/// mostrado antes da luta. Joga pelas mesmas regras do jogador.
/// </summary>
public static class Simulation
{
    private const int MaxRounds = 50;

    /// <summary><paramref name="start"/>: a luta pronta para uma semente.</summary>
    public static (int wins, int fights, double avgRounds) RunFights(Func<ulong, CombatState> start, int fights, FightPolicy policy, ulong firstSeed = 1)
    {
        int wins = 0, rounds = 0;
        for (ulong seed = firstSeed; seed < firstSeed + (ulong)fights; seed++)
        {
            var s = start(seed);
            while (s.Outcome == CombatOutcome.Ongoing && s.Round < MaxRounds)
                s = Next(s, policy).State;
            if (s.Outcome == CombatOutcome.Cleansed)
                wins++;
            rounds += s.Round;
        }
        return (wins, fights, (double)rounds / fights);
    }

    /// <summary>A próxima ação de quem joga desse jeito.</summary>
    public static CombatStep Next(CombatState s, FightPolicy policy)
    {
        if (s.ActionsLeft > 0)
        {
            if (policy == FightPolicy.Reader && Respond(s) is { } skill)
                return CombatRules.UseSkill(s, skill, Target(s));
            // a última ação responde à intenção; as outras golpeiam
            if (policy == FightPolicy.Reader && s.ActionsLeft == 1 && Dodge(s) is { } away)
                return CombatRules.Move(s, away);
            bool canStrike = s.AttacksThisTurn < s.Rules.MaxAttacksPerTurn;
            int target = Target(s);
            if (canStrike && s.Player.Pos.DistanceTo(s.Enemies[target].Pos) <= s.Player.Stats.Range)
                return CombatRules.Attack(s, target);
            if (canStrike && Approach(s, target) is { } to)
                return CombatRules.Move(s, to);
            if (policy != FightPolicy.Reckless && !s.Player.Defending)
                return CombatRules.Defend(s);
        }
        return CombatRules.EndTurn(s);
    }

    /// <summary>
    /// A habilidade que responde à intenção, ou null. No começo do turno, colado e fora do bote: empurra quem vai golpear, e
    /// dá o golpe mais caro em quem não vai. Na última ação, contra mais de um, prepara o contra-ataque.
    /// </summary>
    private static int? Respond(CombatState s)
    {
        var skills = s.Player.Stats.Skills;
        var foe = s.Enemies[Target(s)];
        if (skills.IsEmpty || s.Enemies.Any(e => e.Marked.Contains(s.Player.Pos)))
            return null;
        bool alone = s.Enemies.Count(e => e.Up) == 1;
        Skill? pick = null;
        if (s.ActionsLeft == s.Rules.PlayerActions && alone && foe.Pos.DistanceTo(s.Player.Pos) <= s.Player.Stats.Range)
            pick = foe.Intent == Intent.Strike ? skills.FirstOrDefault(k => k.Push > 0) : skills.Where(k => k.Kind == SkillKind.Attack).MaxBy(k => k.Cost);
        else if (s.ActionsLeft == 1 && !alone && s.Player.Counter == null)
            pick = skills.FirstOrDefault(k => k.Kind == SkillKind.Counter);
        return pick is null ? null : skills.IndexOf(pick);
    }

    /// <summary>O inimigo mais perto; empate, o mais ferido.</summary>
    private static int Target(CombatState s) => Enumerable.Range(0, s.Enemies.Length).Where(i => s.Enemies[i].Up)
        .OrderBy(i => s.Enemies[i].Pos.DistanceTo(s.Player.Pos)).ThenBy(i => s.Enemies[i].Hp).First();

    private static GridPos? Approach(CombatState s, int target)
    {
        var goal = s.Enemies[target].Pos;
        var cells = CombatRules.Reachable(s);
        return cells.Count == 0 ? null : cells.OrderBy(c => Math.Max(c.Key.DistanceTo(goal), s.Player.Stats.Range)).ThenBy(c => c.Value)
            .ThenBy(c => Math.Abs(c.Key.Y - goal.Y)).First().Key;
    }

    /// <summary>O Passo que tira da linha do bote ou do meio de dois, ficando perto do alvo.</summary>
    private static GridPos? Dodge(CombatState s)
    {
        var marked = s.Enemies.Where(e => e.Up).SelectMany(e => e.Marked).ToHashSet();
        if (!marked.Contains(s.Player.Pos))
            return null;
        var goal = s.Enemies[Target(s)].Pos;
        List<GridPos> steps = [.. CombatRules.Reachable(s).Where(c => c.Value == 1 && !marked.Contains(c.Key)).Select(c => c.Key)
            .OrderBy(c => c.DistanceTo(goal)).ThenBy(c => c.Y).ThenBy(c => c.X)];
        return steps.Count == 0 ? null : steps[0];
    }
}

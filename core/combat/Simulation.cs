using System;
using System.Linq;
using Eras.Core.Content;

namespace Eras.Core.Combat;

/// <summary>
/// Roda muitas lutas com sementes seguidas, para o balanceamento (testes com Trait "Balanceamento").
/// O tocado chega do lado do inimigo e golpeia até 2 vezes; o Careful guarda a última ação para defender quando o
/// inimigo vai morder.
/// </summary>
public static class Simulation
{
    public static (int wins, int fights, double avgRounds) RunFights(Rules rules, FighterStats player, FighterStats enemy,
        int fights, FightPolicy policy, ulong firstSeed = 1)
    {
        int wins = 0, rounds = 0;
        for (ulong seed = firstSeed; seed < firstSeed + (ulong)fights; seed++)
        {
            var s = CombatRules.Start(rules, 7, 5, player, new GridPos(1, 2), enemy, new GridPos(5, 2), seed);
            while (s.Outcome == CombatOutcome.Ongoing && s.Round < 50)
                s = PlayTurn(s, policy);
            if (s.Outcome == CombatOutcome.Cleansed)
                wins++;
            rounds += s.Round;
        }
        return (wins, fights, (double)rounds / fights);
    }

    private static CombatState PlayTurn(CombatState s, FightPolicy policy)
    {
        if (s.Player.Pos.DistanceTo(s.Enemy.Pos) > s.Player.Stats.Range)
        {
            var spots = Neighbors(s.Enemy.Pos).Where(p => s.InGrid(p) && p.DistanceTo(s.Player.Pos) <= s.Player.Stats.Move)
                .OrderBy(p => p.DistanceTo(s.Player.Pos)).ToArray();
            if (spots.Length > 0)
                s = CombatRules.Move(s, spots[0]).State;
        }
        bool guard = policy == FightPolicy.Careful && s.EnemyIntent == Intent.Bite;
        while (s.Outcome == CombatOutcome.Ongoing && s.ActionsLeft > (guard ? 1 : 0))
        {
            var a = CombatRules.Attack(s);
            if (!a.Ok)
                break;
            s = a.State;
        }
        if (guard && s.Outcome == CombatOutcome.Ongoing)
            s = CombatRules.Defend(s).State;
        return s.Outcome == CombatOutcome.Ongoing ? CombatRules.EndTurn(s).State : s;
    }

    private static GridPos[] Neighbors(GridPos p) =>
        [new(p.X - 1, p.Y), new(p.X + 1, p.Y), new(p.X, p.Y - 1), new(p.X, p.Y + 1)];
}

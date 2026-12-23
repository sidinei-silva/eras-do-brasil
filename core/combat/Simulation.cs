using Eras.Core.Content;

namespace Eras.Core.Combat;

/// <summary>
/// Roda muitas lutas com sementes seguidas, para o balanceamento (testes com Trait "Balanceamento").
/// O tocado começa na Frente e o inimigo Atrás, e golpeia até 2 vezes; o Careful guarda a última ação para defender quando o
/// inimigo vai morder. playerHp: começa com a vida que sobrou (o risco mostrado antes da luta).
/// </summary>
public static class Simulation
{
    public static (int wins, int fights, double avgRounds) RunFights(Rules rules, FighterStats player, FighterStats enemy,
        int fights, FightPolicy policy, ulong firstSeed = 1, int? playerHp = null)
    {
        int wins = 0, rounds = 0;
        for (ulong seed = firstSeed; seed < firstSeed + (ulong)fights; seed++)
        {
            var s = CombatRules.Start(rules, player, Row.Front, enemy, Row.Back, seed);
            if (playerHp is { } hp)
                s = s with { Player = s.Player with { Hp = hp } };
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
}

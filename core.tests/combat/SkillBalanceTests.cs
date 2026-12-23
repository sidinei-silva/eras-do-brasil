using System.Collections.Concurrent;
using Eras.Core.Combat;
using Xunit.Abstractions;

namespace Eras.Core.Tests.Combat;

/// <summary>
/// As habilidades do Inácio dão escolha? A cada turno, joga cada plano muitas vezes até o fim da luta e fica com o que
/// mais ganha. Se o mesmo plano for o melhor em mais de 60% dos turnos, não há escolha.
/// </summary>
[Trait("Balanceamento", "fatia1")]
public class SkillBalanceTests(ITestOutputHelper output)
{
    private const int Fights = 120, Rollouts = 60;

    // g golpe, d defender, c contra-ataque, e empurrão, x golpe certeiro, a chegar perto, p sair da linha do bote
    private static readonly string[] Plans = ["ggd", "ggc", "ggp", "gdc", "ed", "ec", "ep", "ge", "x", "agg", "agd", "agc", "ae", "add", "adc"];

    [Fact]
    public void UseSkill_UmContraUm_NenhumTurnoEhSempreOMelhor() =>
        Mede("1x1", s => TestData.Fight(s, new GridPos(3, 2), new GridPos(7, 2), TestData.ComInacio, obstacles: [new GridPos(5, 1), new GridPos(6, 1)]));

    [Fact]
    public void UseSkill_UmContraTres_NenhumTurnoEhSempreOMelhor() =>
        Mede("1x3", s => TestData.Group(s, new GridPos(3, 2), TestData.ComInacio with { MaxHp = 40 }, [new GridPos(5, 2)],
            (TestData.Bruto with { MaxHp = 9 }, new GridPos(7, 1)), (TestData.Bruto with { MaxHp = 9 }, new GridPos(7, 3)), (TestData.Atirador with { MaxHp = 7 }, new GridPos(9, 2))));

    private void Mede(string name, Func<ulong, CombatState> start)
    {
        var best = new ConcurrentBag<(string plan, string intent)>();
        int wins = 0;
        Parallel.For(1, Fights + 1, seed =>
        {
            var s = start((ulong)seed);
            while (s.Outcome == CombatOutcome.Ongoing && s.Round < 30)
            {
                var plan = Plans.Where(p => Play(s, p).ok).OrderByDescending(p => Value(s, p)).DefaultIfEmpty("").First();
                if (plan != "")
                    best.Add((plan.Replace("a", ""), s.Enemies.First(e => e.Up).Intent + (s.Enemies.Any(e => e.Up && e.Marked.Contains(s.Player.Pos)) ? "+bote" : "")));
                s = End(plan == "" ? Walk(s) : Play(s, plan).state);
            }
            if (s.Outcome == CombatOutcome.Cleansed)
                Interlocked.Increment(ref wins);
        });
        output.WriteLine($"{name}: ganhou {wins}/{Fights}, {best.Count} turnos");
        var share = best.GroupBy(b => b.plan).Select(g => (g.Key, pct: g.Count() * 100.0 / best.Count)).OrderByDescending(g => g.pct).ToList();
        output.WriteLine(string.Join("  ", share.Select(g => $"{g.Key} {g.pct:F0}%")));
        foreach (var i in best.GroupBy(b => b.intent).OrderByDescending(g => g.Count()))
            output.WriteLine($"  {i.Key} ({i.Count()}): " + string.Join("  ", i.GroupBy(b => b.plan).OrderByDescending(g => g.Count()).Take(5).Select(g => $"{g.Key} {g.Count() * 100 / i.Count()}%")));
        foreach (char skill in "ecx")
            Assert.True(best.Any(b => b.plan.Contains(skill)), $"{skill} nunca é a melhor");
        Assert.True(share[0].pct <= 60, $"{share[0].Key} é a melhor em {share[0].pct:F0}%");
    }

    private static double Value(CombatState s, string plan)
    {
        double sum = 0;
        for (ulong k = 1; k <= Rollouts; k++)
        {
            var t = End(Play(s with { Rng = new Eras.Core.Dice.Rng(k * 7919 + (ulong)s.Round, 0) }, plan).state);
            while (t.Outcome == CombatOutcome.Ongoing && t.Round < 30)
                t = Simulation.Next(t, FightPolicy.Reader).State;
            if (t.Outcome == CombatOutcome.Cleansed)
                sum += 1 + (double)t.Player.Hp / t.Player.Stats.MaxHp;
        }
        return sum;
    }

    private static CombatState End(CombatState s) => s.Outcome == CombatOutcome.Ongoing ? CombatRules.EndTurn(s).State : s;

    private static CombatState Walk(CombatState s) => Play(s, "a").state;

    private static (CombatState state, bool ok) Play(CombatState s, string plan)
    {
        bool ok = true;
        foreach (char c in plan)
        {
            if (s.Outcome != CombatOutcome.Ongoing)
                break;
            int near = Enumerable.Range(0, s.Enemies.Length).Where(i => s.Enemies[i].Up).OrderBy(i => s.Enemies[i].Pos.DistanceTo(s.Player.Pos)).ThenBy(i => s.Enemies[i].Hp).First();
            var goal = s.Enemies[near].Pos;
            var marked = s.Enemies.Where(e => e.Up).SelectMany(e => e.Marked).ToHashSet();
            var cells = CombatRules.Reachable(s);
            CombatStep? step = c switch
            {
                'g' => CombatRules.Attack(s, near),
                'd' => CombatRules.Defend(s),
                'e' => CombatRules.UseSkill(s, 0, near),
                'c' => CombatRules.UseSkill(s, 1),
                'x' => CombatRules.UseSkill(s, 2, near),
                'a' when goal.DistanceTo(s.Player.Pos) > 1 && cells.Count > 0 =>
                    CombatRules.Move(s, cells.OrderBy(k => Math.Max(1, k.Key.DistanceTo(goal))).ThenBy(k => k.Value).ThenBy(k => Math.Abs(k.Key.Y - goal.Y)).First().Key),
                'p' when marked.Contains(s.Player.Pos) && cells.Any(k => k.Value == 1 && !marked.Contains(k.Key)) =>
                    CombatRules.Move(s, cells.Where(k => k.Value == 1 && !marked.Contains(k.Key)).OrderBy(k => k.Key.DistanceTo(goal)).First().Key),
                _ => null
            };
            if (step is not { Ok: true })
                ok = false;
            else
                s = step.State;
        }
        return (s, ok);
    }
}

using Eras.Core.Combat;
using Xunit.Abstractions;

namespace Eras.Core.Tests.Combat;

/// <summary>A primeira luta ensina a ler a intenção: quem lê ganha bem mais que quem repete o mesmo turno.</summary>
[Trait("Balanceamento", "fatia1")]
public class BalanceTests(ITestOutputHelper output)
{
    private const int Fights = 1000;

    private int Wins(string name, Func<ulong, CombatState> start, FightPolicy policy)
    {
        var (wins, fights, rounds) = Simulation.RunFights(start, Fights, policy);
        output.WriteLine($"{name} {policy}: {wins * 100.0 / fights:F1}% em {rounds:F1} rodadas");
        return wins;
    }

    private static CombatState Primeira(ulong seed) => TestData.Fight(seed, new GridPos(3, 2), new GridPos(7, 2), obstacles: [new GridPos(5, 1), new GridPos(6, 1)]);

    [Fact]
    public void RunFights_PrimeiraLuta_QuemLeAIntencaoGanhaMais()
    {
        int le = Wins("teiú", Primeira, FightPolicy.Reader);
        int repete = Wins("teiú", Primeira, FightPolicy.Fixed);
        int soBate = Wins("teiú", Primeira, FightPolicy.Reckless);
        Assert.InRange(le, Fights * 95 / 100, Fights * 995 / 1000);
        Assert.True(le > repete + Fights * 10 / 100, $"lê {le}, repete {repete}");
        Assert.True(repete > soBate, $"repete {repete}, só bate {soBate}");
    }

    [Fact]
    public void RunFights_ComAsHabilidadesDoInacio_AcabaAntesDoQueComORustico()
    {
        static CombatState Com(ulong seed) => TestData.Fight(seed, new GridPos(3, 2), new GridPos(7, 2), TestData.ComInacio, obstacles: [new GridPos(5, 1), new GridPos(6, 1)]);
        Assert.True(Wins("com habilidades", Com, FightPolicy.Reader) >= Wins("rústico", Primeira, FightPolicy.Reader));
        Assert.True(Simulation.RunFights(Com, Fights, FightPolicy.Reader).avgRounds < Simulation.RunFights(Primeira, Fights, FightPolicy.Reader).avgRounds);
    }

    [Fact]
    public void RunFights_ComPoucaVida_GanhaMenos() =>
        Assert.True(Wins("ferido", s => Primeira(s) is var f ? f with { Player = f.Player with { Hp = 8 } } : f, FightPolicy.Reader)
                    < Wins("cheio", Primeira, FightPolicy.Reader));

    [Fact]
    public void RunFights_UmContraTres_AcabaEmPoucasRodadas()
    {
        static CombatState Grupo(ulong seed) => TestData.Group(seed, new GridPos(3, 2), TestData.Tocado with { AttackBonus = 3, MaxHp = 40 }, [new GridPos(5, 2)],
            (TestData.Bruto with { MaxHp = 7 }, new GridPos(7, 1)), (TestData.Bruto with { MaxHp = 7 }, new GridPos(7, 3)), (TestData.Atirador with { MaxHp = 5 }, new GridPos(9, 2)));
        Wins("1x3", Grupo, FightPolicy.Reader);
        Wins("1x3", Grupo, FightPolicy.Fixed);
        var (_, _, rounds) = Simulation.RunFights(Grupo, Fights, FightPolicy.Reader);
        Assert.InRange(rounds, 3, 8);
    }
}

using Eras.Core.Combat;
using Xunit.Abstractions;

namespace Eras.Core.Tests.Combat;

/// <summary>
/// A primeira luta ensina golpe e defesa: pesa (às vezes derruba, e a Margarida puxa de volta), quem defende ganha mais
/// que quem só bate, e os dois ganham a grande maioria.
/// </summary>
[Trait("Balanceamento", "fatia1")]
public class BalanceTests(ITestOutputHelper output)
{
    [Fact]
    public void RunFights_TocadoQueDefende_GanhaMaisQueQuemSoBate()
    {
        var (wins, fights, rounds) = Simulation.RunFights(TestData.Rules, TestData.Tocado, TestData.Teiu, 1000, FightPolicy.Careful);
        output.WriteLine($"defende: {wins}/{fights}, {rounds:F1} turnos");
        var (soBate, _, _) = Simulation.RunFights(TestData.Rules, TestData.Tocado, TestData.Teiu, 1000, FightPolicy.Reckless);
        Assert.InRange(wins, fights * 90 / 100, fights * 97 / 100);
        Assert.True(wins > soBate, $"defende {wins}, só bate {soBate}");
    }

    [Fact]
    public void RunFights_TocadoQueSoBate_GanhaAMaioriaMasCai()
    {
        var (wins, fights, rounds) = Simulation.RunFights(TestData.Rules, TestData.Tocado, TestData.Teiu, 1000, FightPolicy.Reckless);
        output.WriteLine($"só bate: {wins}/{fights}, {rounds:F1} turnos");
        Assert.InRange(wins, fights * 85 / 100, fights * 96 / 100);
    }

    [Fact]
    public void RunFights_ComPoucaVida_GanhaMenos()
    {
        var (cheio, _, _) = Simulation.RunFights(TestData.Rules, TestData.Tocado, TestData.Teiu, 300, FightPolicy.Careful);
        var (ferido, _, _) = Simulation.RunFights(TestData.Rules, TestData.Tocado, TestData.Teiu, 300, FightPolicy.Careful, playerHp: 6);
        Assert.True(ferido < cheio, $"ferido {ferido}, cheio {cheio}");
    }
}

using Eras.Core.Combat;
using Eras.Core.Dice;

namespace Eras.Core.Tests.Combat;

public class DiceExprTests
{
    [Theory]
    [InlineData("1d6", 1, 6, 0)]
    [InlineData("2d6+1", 2, 6, 1)]
    [InlineData("d4", 1, 4, 0)]
    [InlineData("1d8 - 2", 1, 8, -2)]
    public void Parse_Texto_LeDadoEBonus(string text, int count, int sides, int bonus) =>
        Assert.Equal(new DiceExpr(count, sides, bonus), DiceExpr.Parse(text));

    [Fact]
    public void Parse_SemD_Recusa() => Assert.Throws<FormatException>(() => DiceExpr.Parse("6"));

    [Fact]
    public void Roll_DuasVezes_RolaODobroDeDadosESomaOBonusUmaVez()
    {
        var (total, rolls, next) = new DiceExpr(1, 6, 1).Roll(new Rng(7, 0), 2);
        Assert.Equal(2, rolls.Length);
        Assert.Equal(rolls.Sum() + 1, total);
        Assert.Equal(2UL, next.Counter);
    }
}

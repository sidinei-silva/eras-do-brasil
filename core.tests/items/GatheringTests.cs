using Eras.Core.Dice;
using Eras.Core.Items;

namespace Eras.Core.Tests.Items;

public class GatheringTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(9, 1)]
    [InlineData(10, 2)]
    [InlineData(20, 3)]
    public void Gather_PeloGrau_RendeSemNuncaZerar(int natural, int amount)
    {
        var (roll, got, _) = Gathering.Gather(TestData.Rules, 0, new Rng(TestData.SeedWithFirstD20(natural), 0));
        Assert.Equal(natural, roll.Natural);
        Assert.Equal(amount, got);
    }
}

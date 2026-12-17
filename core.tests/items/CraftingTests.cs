using Eras.Core.Items;

namespace Eras.Core.Tests.Items;

public class CraftingTests
{
    private static readonly Recipe Facao = new("facao_rustico",
        [new ItemStack("galho", 2), new ItemStack("pedra", 1), new ItemStack("fibra", 2)]);

    [Fact]
    public void Craft_ComOMaterial_GastaOMaterialEDaAArma()
    {
        var inv = Inventory.Empty.Add("galho", 3).Add("pedra", 1).Add("fibra", 2);
        var r = Crafting.Craft(inv, Facao, "Facão rústico");
        Assert.True(r.Ok);
        Assert.Equal(1, r.Inventory.Count("facao_rustico"));
        Assert.Equal(1, r.Inventory.Count("galho"));
        Assert.Equal(0, r.Inventory.Count("pedra"));
        Assert.Equal("Fabricou Facão rústico", r.Log);
    }

    [Fact]
    public void Craft_SemOMaterial_NaoMudaEDizOQueFalta()
    {
        var inv = Inventory.Empty.Add("galho", 2);
        var r = Crafting.Craft(inv, Facao, "Facão rústico");
        Assert.False(r.Ok);
        Assert.Same(inv, r.Inventory);
        Assert.Equal("Falta: 1 pedra, 2 fibra", r.Log);
    }
}

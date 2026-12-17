using Eras.Core.Items;

namespace Eras.Core.Tests.Items;

public class InventoryTests
{
    [Fact]
    public void Add_ItemNovo_ContaAQuantidade()
    {
        var inv = Inventory.Empty.Add("galho", 2);
        Assert.Equal(2, inv.Count("galho"));
        Assert.Equal(0, inv.Count("pedra"));
    }

    [Fact]
    public void Remove_SemOBastante_DevolveNullENadaMuda()
    {
        var inv = Inventory.Empty.Add("galho");
        Assert.Null(inv.Remove("galho", 2));
        Assert.Equal(1, inv.Count("galho"));
    }

    [Fact]
    public void Remove_TudoDoItem_TiraDaLista()
    {
        var inv = Inventory.Empty.Add("galho", 2).Remove("galho", 2)!;
        Assert.False(inv.Items.ContainsKey("galho"));
    }

    [Fact]
    public void Missing_FaltaParte_DevolveADiferenca()
    {
        var inv = Inventory.Empty.Add("galho", 1).Add("pedra", 1);
        var falta = inv.Missing([new ItemStack("galho", 2), new ItemStack("pedra", 1), new ItemStack("fibra", 2)]);
        Assert.Equal([new ItemStack("galho", 1), new ItemStack("fibra", 2)], falta.ToArray());
    }
}

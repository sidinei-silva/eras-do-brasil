using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Eras.Core.Items;

/// <summary>
/// Fabricar com a receita. A arma básica não tem teste de d20 (decisão D4 da fatia 1: ensina o craft sem frustrar):
/// com o material, sai sempre. O teste entra no T1 de ancestral.
/// </summary>
public static class Crafting
{
    public static CraftResult Craft(Inventory inventory, Recipe recipe, string resultName)
    {
        var missing = inventory.Missing(recipe.Ingredients);
        if (!missing.IsEmpty)
            return new CraftResult(false, inventory, missing,
                "Falta: " + string.Join(", ", missing.Select(m => $"{m.Amount} {m.Item}")));
        var inv = inventory;
        foreach (var i in recipe.Ingredients)
            inv = inv.Remove(i.Item, i.Amount)!;
        return new CraftResult(true, inv.Add(recipe.Result), missing, $"Fabricou {resultName}");
    }
}

using System.Collections.Immutable;

namespace Eras.Core.Items;

/// <summary>Uma receita: os materiais que viram 1 do item. Vem da ficha do item (campo recipe), não do código.</summary>
public sealed record Recipe(string Result, ImmutableArray<ItemStack> Ingredients);

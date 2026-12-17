using System.Collections.Immutable;

namespace Eras.Core.Items;

/// <summary>O resultado de fabricar: o inventário novo (ou o mesmo, se faltou material), o que faltou e a linha do log.</summary>
public sealed record CraftResult(bool Ok, Inventory Inventory, ImmutableArray<ItemStack> Missing, string Log);

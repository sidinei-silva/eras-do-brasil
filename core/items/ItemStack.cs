namespace Eras.Core.Items;

/// <summary>Uma quantidade de um item (id sem o prefixo "item:").</summary>
public readonly record struct ItemStack(string Item, int Amount);

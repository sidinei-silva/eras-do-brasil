using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Collections.Immutable;

namespace Eras.Core.Items;

/// <summary>
/// O inventário: quanto de cada item. Imutável: cada operação devolve um novo. Sem limite de pilha na fatia 1
/// (os materiais T1 são poucos).
/// </summary>
public sealed record Inventory(ImmutableDictionary<string, int> Items)
{
    public static readonly Inventory Empty = new(ImmutableDictionary<string, int>.Empty);

    public int Count(string item) => Items.TryGetValue(item, out var n) ? n : 0;

    public Inventory Add(string item, int amount = 1)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        return new Inventory(Items.SetItem(item, Count(item) + amount));
    }

    /// <summary>Tira a quantidade; devolve null se não houver o bastante (nada muda).</summary>
    public Inventory? Remove(string item, int amount = 1)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        int left = Count(item) - amount;
        if (left < 0)
            return null;
        return new Inventory(left == 0 ? Items.Remove(item) : Items.SetItem(item, left));
    }

    /// <summary>O que falta para ter todas as pilhas pedidas (vazio = tem tudo).</summary>
    public ImmutableArray<ItemStack> Missing(IEnumerable<ItemStack> wanted) =>
        wanted.Where(w => Count(w.Item) < w.Amount).Select(w => new ItemStack(w.Item, w.Amount - Count(w.Item))).ToImmutableArray();
}

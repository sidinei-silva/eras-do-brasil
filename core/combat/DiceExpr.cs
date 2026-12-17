using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Collections.Immutable;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>Um dado de dano como "1d6+1": quantos dados, de quantos lados e o bônus fixo.</summary>
public readonly record struct DiceExpr(int Count, int Sides, int Bonus)
{
    public static DiceExpr Parse(string text)
    {
        var t = text.Replace(" ", "").ToLowerInvariant();
        int d = t.IndexOf('d');
        if (d < 0)
            throw new FormatException($"dado inválido: {text}");
        int count = d == 0 ? 1 : int.Parse(t[..d]);
        var rest = t[(d + 1)..];
        int sign = rest.IndexOfAny(['+', '-']);
        int sides = int.Parse(sign < 0 ? rest : rest[..sign]);
        int bonus = sign < 0 ? 0 : int.Parse(rest[sign..]);
        if (count <= 0 || sides <= 0)
            throw new FormatException($"dado inválido: {text}");
        return new DiceExpr(count, sides, bonus);
    }

    /// <summary>Rola os dados (times vezes cada, para o crítico que dobra os dados) e soma o bônus uma vez.</summary>
    public (int total, ImmutableArray<int> rolls, Rng next) Roll(Rng rng, int times = 1)
    {
        var rolls = ImmutableArray.CreateBuilder<int>();
        for (int i = 0; i < Count * times; i++)
        {
            var (v, n) = rng.Roll(Sides);
            rolls.Add(v);
            rng = n;
        }
        return (Math.Max(0, rolls.Sum() + Bonus), rolls.ToImmutable(), rng);
    }

    public override string ToString() => $"{Count}d{Sides}" + (Bonus > 0 ? $"+{Bonus}" : Bonus < 0 ? $"{Bonus}" : "");
}

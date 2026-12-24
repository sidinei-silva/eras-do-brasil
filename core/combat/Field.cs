using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Eras.Core.Combat;

/// <summary>O campo da luta: o tamanho em casas e os obstáculos (uma casa cada). Sabe achar caminho e ver cobertura.</summary>
public sealed record Field(int Width, int Height, ImmutableArray<GridPos> Obstacles)
{
    private static readonly (int dx, int dy)[] Around =
        [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];   // reto antes da diagonal: o caminho fica natural

    public bool Contains(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

    /// <summary>As casas onde dá para parar andando até <paramref name="steps"/>, com quantas casas cada uma custa.</summary>
    public Dictionary<GridPos, int> Reachable(GridPos from, int steps, IReadOnlyCollection<GridPos> occupied) =>
        Spread(from, steps, occupied).cost;

    /// <summary>As casas do caminho mais curto até <paramref name="to"/>, sem a de saída; vazio se não dá para chegar.</summary>
    public ImmutableArray<GridPos> Path(GridPos from, GridPos to, IReadOnlyCollection<GridPos> occupied)
    {
        var came = Spread(from, Width * Height, occupied).came;
        var path = new Stack<GridPos>();
        for (var p = to; came.TryGetValue(p, out var before); p = before)
            path.Push(p);
        return [.. path];
    }

    private (Dictionary<GridPos, int> cost, Dictionary<GridPos, GridPos> came) Spread(GridPos from, int steps, IReadOnlyCollection<GridPos> occupied)
    {
        var came = new Dictionary<GridPos, GridPos>();
        var cost = new Dictionary<GridPos, int> { [from] = 0 };
        var queue = new Queue<GridPos>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            if (cost[p] == steps)
                continue;
            foreach (var (dx, dy) in Around)
            {
                var n = p.Offset(dx, dy);
                if (!Contains(n) || cost.ContainsKey(n) || Obstacles.Contains(n) || occupied.Contains(n))
                    continue;
                // não passa entre dois obstáculos que se tocam na diagonal
                if (dx != 0 && dy != 0 && Obstacles.Contains(p.Offset(dx, 0)) && Obstacles.Contains(p.Offset(0, dy)))
                    continue;
                (cost[n], came[n]) = (cost[p] + 1, p);
                queue.Enqueue(n);
            }
        }
        cost.Remove(from);
        return (cost, came);
    }

    /// <summary>A linha do atirador ao alvo cruza um obstáculo? Lutador não dá cobertura.</summary>
    public bool HasCover(GridPos from, GridPos to)
    {
        int steps = from.DistanceTo(to) * 2;
        for (int i = 1; i < steps; i++)
        {
            // o centro da casa no ponto i da linha, arredondado em inteiros
            var p = new GridPos(RoundDiv(from.X * (steps - i) + to.X * i, steps), RoundDiv(from.Y * (steps - i) + to.Y * i, steps));
            if (p != from && p != to && Obstacles.Contains(p))
                return true;
        }
        return false;
    }

    /// <summary>As casas em linha a partir de <paramref name="from"/> na direção do alvo; vazio se ele não está alinhado.</summary>
    public ImmutableArray<GridPos> LineToward(GridPos from, GridPos target, int length)
    {
        int dx = target.X - from.X, dy = target.Y - from.Y;
        if ((dx, dy) == (0, 0) || (dx != 0 && dy != 0 && Math.Abs(dx) != Math.Abs(dy)))
            return [];
        var line = ImmutableArray.CreateBuilder<GridPos>();
        var p = from;
        for (int i = 0; i < length; i++)
        {
            p = p.Offset(Math.Sign(dx), Math.Sign(dy));
            if (!Contains(p) || Obstacles.Contains(p))
                break;
            line.Add(p);
        }
        return line.ToImmutable();
    }

    private static int RoundDiv(int a, int b) => (2 * a + b) / (2 * b);
}

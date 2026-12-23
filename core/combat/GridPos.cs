namespace Eras.Core.Combat;

/// <summary>Uma casa da grade de combate. A diagonal vale 1, para andar e para alcance.</summary>
public readonly record struct GridPos(int X, int Y)
{
    public int DistanceTo(GridPos o) => System.Math.Max(System.Math.Abs(X - o.X), System.Math.Abs(Y - o.Y));

    public GridPos Offset(int dx, int dy) => new(X + dx, Y + dy);
}

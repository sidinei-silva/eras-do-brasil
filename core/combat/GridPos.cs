using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Eras.Core.Combat;

/// <summary>Uma casa da grade de combate. Distância em passos de casa (sem diagonal): do lado = 1.</summary>
public readonly record struct GridPos(int X, int Y)
{
    public int DistanceTo(GridPos o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
}

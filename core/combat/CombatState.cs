using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Eras.Core.Content;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>
/// O estado inteiro da luta (função pura: cada ação devolve um novo). É sempre o turno do jogador quando ele age: o
/// turno dos inimigos roda inteiro dentro de EndTurn. Setup: o jogador ainda pode escolher de graça onde começa.
/// </summary>
public sealed record CombatState(Rules Rules, Field Field, Fighter Player, ImmutableArray<Fighter> Enemies, int ActionsLeft,
    int AttacksThisTurn, Rng Rng, int Round, bool Setup, CombatOutcome Outcome)
{
    /// <summary>As casas de quem está de pé.</summary>
    public HashSet<GridPos> Occupied() => [Player.Pos, .. Enemies.Where(e => e.Up).Select(e => e.Pos)];
}

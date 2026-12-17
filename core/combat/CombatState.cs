using Eras.Core.Content;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>
/// O estado inteiro da luta (função pura: cada ação devolve um novo). A grade é Width × Height; é sempre o turno do
/// jogador quando ele age (o turno do inimigo roda inteiro dentro de EndTurn).
/// </summary>
public sealed record CombatState(Rules Rules, int Width, int Height, Fighter Player, Fighter Enemy, int ActionsLeft,
    int AttacksThisTurn, Rng Rng, int Round, Intent EnemyIntent, CombatOutcome Outcome)
{
    public bool InGrid(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;
}

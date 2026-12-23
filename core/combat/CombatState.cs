using Eras.Core.Content;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>
/// O estado inteiro da luta (função pura: cada ação devolve um novo). É sempre o turno do jogador quando ele
/// age (o turno do inimigo roda inteiro dentro de EndTurn). ShiftsThisTurn conta as trocas de posição do turno.
/// </summary>
public sealed record CombatState(Rules Rules, Fighter Player, Fighter Enemy, int ActionsLeft,
    int AttacksThisTurn, int ShiftsThisTurn, Rng Rng, int Round, Intent EnemyIntent, CombatOutcome Outcome);

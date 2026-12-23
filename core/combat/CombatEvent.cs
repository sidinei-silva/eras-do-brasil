using System.Collections.Immutable;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>
/// Uma coisa que aconteceu na luta, na ordem, para a tela mostrar: a linha do registro e, se houver, quem fez, em
/// quem, a casa para onde foi, o teste de d20, os dados de dano e o dano. Lutador 0 é o jogador; 1 em diante, os inimigos.
/// </summary>
public sealed record CombatEvent(string Text, int Actor = -1, int Victim = -1, GridPos? To = null, CheckRoll? Roll = null,
    ImmutableArray<int> DamageDice = default, int Damage = 0);

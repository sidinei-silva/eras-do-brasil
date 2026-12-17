using System.Collections.Immutable;

namespace Eras.Core.Combat;

/// <summary>O que uma ação devolve: o estado novo, se valeu (senão o estado é o mesmo) e as linhas do log.</summary>
public sealed record CombatStep(CombatState State, bool Ok, ImmutableArray<string> Log);

using System.Collections.Immutable;
using System.Linq;

namespace Eras.Core.Combat;

/// <summary>O que uma ação devolve: o estado novo, se valeu (senão o estado é o mesmo) e o que aconteceu, na ordem.</summary>
public sealed record CombatStep(CombatState State, bool Ok, ImmutableArray<CombatEvent> Events)
{
    public ImmutableArray<string> Log => [.. Events.Select(e => e.Text)];
}

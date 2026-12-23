using Eras.Core.Content;
using Eras.Core.Dice;

namespace Eras.Core.Items;

/// <summary>
/// Coletar um ponto do mapa: um teste de d20 (Sabedoria Ancestral, que só vem de equipamento) contra a CD do tier, e o
/// grau decide quanto o ponto rende. A falha ainda rende um: coletar nunca trava o jogo.
/// </summary>
public static class Gathering
{
    public static (CheckRoll roll, int amount, Rng next) Gather(Rules rules, int wisdom, Rng rng)
    {
        var (roll, next) = CheckRoll.Roll(rng, wisdom, rules.GatherDc);
        return (roll, rules.GatherYield[(int)roll.Degree], next);
    }
}

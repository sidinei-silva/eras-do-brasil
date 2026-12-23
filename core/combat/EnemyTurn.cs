using System.Collections.Generic;
using System.Linq;

namespace Eras.Core.Combat;

/// <summary>
/// Como o inimigo decide e age. A intenção é escolhida no fim do turno dos inimigos e mostrada; no turno dele, cumpre. Se
/// ficou impossível (o jogador saiu da linha do bote), chega e golpeia.
/// </summary>
internal static class EnemyTurn
{
    /// <summary>A intenção do inimigo i (1 em diante) para o próximo turno, vista do estado atual.</summary>
    public static Intent Choose(CombatState s, int i)
    {
        var e = s.Enemies[i - 1];
        if (e.Stats.Curls && !e.CurlUsed && e.Hp * 2 <= e.Stats.MaxHp)
            return Intent.Curl;
        if (e.Stats.Pounce != null && !e.PouncedLast && e.Marked.IsEmpty && PounceLine(s, e).Contains(s.Player.Pos))
            return Intent.Pounce;
        int speed = CombatRules.Speed(s.Rules, e.Stats);
        // com uma ação guardada para o golpe
        int steps = (e.Stats.Actions - 1) * speed + (e.Stats.Pursue ? 1 : 0);
        var cells = Cells(s, i, steps);
        if (!cells.Keys.Any(c => InRange(s, e, c)))
            return Intent.Approach;
        if (!e.Stats.IsMelee)
            return Intent.Shoot;
        return e.Pos.DistanceTo(s.Player.Pos) > 1 && cells.Keys.Any(c => Flanks(s, i, c)) ? Intent.Surround : Intent.Strike;
    }

    public static void Play(CombatTurn t, int i)
    {
        t[i] = t[i] with { Defending = false, ReactionUsed = false };
        if (!t[i].Marked.IsEmpty)
            Land(t, i);
        if (!t[0].Up)
            return;
        var e = t[i];
        if (e.Intent == Intent.Curl)
        {
            t[i] = e with { Defending = true, CurlUsed = true };
            t.Say(new CombatEvent($"{e.Stats.Name} se enroscou: Defesa +{t.State.Rules.DefendBonus}.", i));
            return;
        }
        if (e.Intent == Intent.Pounce && PounceLine(t.State, e) is var line && line.Contains(t[0].Pos))
        {
            t[i] = e with { Marked = [.. line], PouncedLast = true };
            t.Say(new CombatEvent($"{e.Stats.Name} arma o bote: saia das casas.", i));
            return;
        }
        t[i] = e with { PouncedLast = false };
        Fight(t, i);
    }

    /// <summary>O bote cai: acerta quem ficou na linha, sem rolar acerto, e o inimigo avança por ela até onde está livre.</summary>
    private static void Land(CombatTurn t, int i)
    {
        var e = t[i];
        bool hit = e.Marked.Contains(t[0].Pos);
        t[i] = e with { Marked = [] };
        if (hit)
        {
            var (damage, dice, rng) = e.Stats.Pounce!.Value.Roll(t.State.Rng);
            t.State = t.State with { Rng = rng };
            t.Say(new CombatEvent($"O bote pega você. Dano {damage}.", i, 0, DamageDice: dice, Damage: damage, DieSides: e.Stats.Pounce!.Value.Sides));
            t.Hurt(0, damage);
        }
        else
            t.Say(new CombatEvent("O bote passou no vazio.", i));
        var others = t.Others(i);
        var to = e.Marked.TakeWhile(c => !others.Contains(c)).DefaultIfEmpty(e.Pos).Last();
        if (to != e.Pos)
        {
            t[i] = t[i] with { Pos = to };
            t.Say(new CombatEvent($"{e.Stats.Name} avançou pela linha.", i, To: to));
        }
    }

    /// <summary>Chega e golpeia com as ações que tem. Quem atira recua um passo se o jogador está colado.</summary>
    private static void Fight(CombatTurn t, int i)
    {
        int actions = t[i].Stats.Actions, attacks = 0;
        bool freeStep = t[i].Stats.Pursue, moved = false;
        while (actions > 0 && t[0].Up && t[i].Up)
        {
            var e = t[i];
            bool inRange = InRange(t.State, e, e.Pos);
            bool wants = !moved && (e.Intent == Intent.Surround && !Flanks(t.State, i, e.Pos)
                                    || !e.Stats.IsMelee && e.Pos.DistanceTo(t[0].Pos) == 1);
            if (!inRange || wants)
            {
                int speed = CombatRules.Speed(t.State.Rules, e.Stats) + (freeStep ? 1 : 0);
                var to = Destination(t.State, i, Cells(t.State, i, e.Stats.IsMelee || !inRange ? speed : 1));
                moved = true;
                if (to.Key != e.Pos)
                {
                    if (!(freeStep && to.Value == 1))
                        actions--;
                    freeStep = false;
                    t.Walk(i, to.Key, to.Value);
                    continue;
                }
                if (!inRange)
                    return;
            }
            if (attacks >= t.State.Rules.MaxAttacksPerTurn)
                return;
            t.Strike(i, 0, attacks, e.Stats.IsMelee ? "ataca" : "atira");
            attacks++;
            actions--;
        }
    }

    /// <summary>A melhor casa para onde ir agora: de onde alcança (cercando, se der) com menos passos; senão, a mais perto.</summary>
    private static KeyValuePair<GridPos, int> Destination(CombatState s, int i, Dictionary<GridPos, int> cells)
    {
        var e = s.Enemies[i - 1];
        var player = s.Player.Pos;
        var stay = new KeyValuePair<GridPos, int>(e.Pos, 0);
        if (!e.Stats.IsMelee && InRange(s, e, e.Pos))   // atirador colado: o passo para longe
            return cells.Where(c => c.Key.DistanceTo(player) > 1).OrderByDescending(c => c.Key.DistanceTo(player)).ThenBy(Tie).FirstOrDefault(stay);
        var hits = cells.Where(c => InRange(s, e, c.Key)).ToList();
        if (hits.Count > 0)
            return hits.OrderByDescending(c => e.Intent == Intent.Surround && Flanks(s, i, c.Key)).ThenBy(c => c.Value).ThenBy(Tie).First();
        var occupied = s.Occupied();
        occupied.Remove(e.Pos);
        occupied.Remove(player);
        var far = s.Field.Reachable(player, s.Field.Width * s.Field.Height, occupied);
        return cells.Where(c => far.ContainsKey(c.Key)).OrderBy(c => far[c.Key]).ThenBy(c => c.Value).ThenBy(Tie).FirstOrDefault(stay);

        int Tie(KeyValuePair<GridPos, int> c) => System.Math.Abs(c.Key.Y - player.Y) * 100 + c.Key.X;   // empate: a mesma linha do jogador
    }

    /// <summary>As casas aonde o inimigo chega, mais a dele.</summary>
    private static Dictionary<GridPos, int> Cells(CombatState s, int i, int steps)
    {
        var e = s.Enemies[i - 1];
        var occupied = s.Occupied();
        occupied.Remove(e.Pos);
        var cells = s.Field.Reachable(e.Pos, steps, occupied);
        cells[e.Pos] = 0;
        return cells;
    }

    private static bool InRange(CombatState s, Fighter e, GridPos from) => from.DistanceTo(s.Player.Pos) <= e.Stats.Range;

    /// <summary>Desta casa, o inimigo i fica do lado oposto de outro que já está colado no jogador?</summary>
    private static bool Flanks(CombatState s, int i, GridPos cell)
    {
        var p = s.Player.Pos;
        if (cell.DistanceTo(p) != 1)
            return false;
        var opposite = new GridPos(2 * p.X - cell.X, 2 * p.Y - cell.Y);
        return s.Enemies.Where((e, k) => k != i - 1 && e.Up && e.Stats.IsMelee).Any(e => e.Pos == opposite);
    }

    private static System.Collections.Immutable.ImmutableArray<GridPos> PounceLine(CombatState s, Fighter e) =>
        s.Field.LineToward(e.Pos, s.Player.Pos, s.Rules.PounceLength);
}

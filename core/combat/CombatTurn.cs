using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>
/// O rascunho de uma ação enquanto ela é resolvida: guarda o estado parcial e o que já aconteceu. Só vive dentro de uma
/// chamada do CombatRules, que devolve um estado novo; quem chama nunca vê o rascunho. Lutador 0 é o jogador.
/// </summary>
internal sealed class CombatTurn(CombatState state)
{
    private readonly ImmutableArray<CombatEvent>.Builder _events = ImmutableArray.CreateBuilder<CombatEvent>();

    public CombatState State { get; set; } = state;

    public Fighter this[int i]
    {
        get => i == 0 ? State.Player : State.Enemies[i - 1];
        set => State = i == 0 ? State with { Player = value } : State with { Enemies = State.Enemies.SetItem(i - 1, value) };
    }

    public void Say(CombatEvent e) => _events.Add(e);

    public CombatStep Done() => new(State, true, _events.ToImmutable());

    public HashSet<GridPos> Others(int i)
    {
        var o = State.Occupied();
        o.Remove(this[i].Pos);
        return o;
    }

    /// <summary>Um golpe: a reação de quem está colado (se for tiro), o d20 contra a Defesa e o dano.</summary>
    public void Strike(int actor, int victim, int attacksBefore, string verb, bool reaction = false)
    {
        var (a, v) = (this[actor], this[victim]);
        bool pointBlank = !a.Stats.IsMelee && Foes(actor).Any(i => this[i].Pos.DistanceTo(a.Pos) == 1);
        if (pointBlank && !reaction)
        {
            Provoke(actor);
            a = this[actor];
            if (!a.Up)
                return;
        }
        int modifier = a.Stats.AttackBonus - (attacksBefore > 0 ? State.Rules.SecondAttackPenalty : 0)
                       - (pointBlank ? State.Rules.PointBlankPenalty : 0);
        var (roll, rng) = CheckRoll.Roll(State.Rng, modifier, CombatRules.DefenseAgainst(State, victim, actor));
        State = State with { Rng = rng };
        string degree = roll.Degree switch
        {
            Degree.CritSuccess => "crítico",
            Degree.Success => "acerto",
            Degree.Failure => "erro",
            _ => "erro crítico"
        };
        string line = $"{a.Stats.Name} {verb}: {roll.Sum}, {degree}";
        if (roll.Degree < Degree.Success)
        {
            Say(new CombatEvent(line + ".", actor, victim, Roll: roll));
            return;
        }
        var (damage, dice, next) = a.Stats.Damage.Roll(State.Rng, roll.Degree == Degree.CritSuccess ? 2 : 1);
        State = State with { Rng = next };
        Say(new CombatEvent($"{line}. Dano {damage}.", actor, victim, Roll: roll, DamageDice: dice, Damage: damage));
        Hurt(victim, damage);
    }

    /// <summary>Tira vida e vê se a luta acabou.</summary>
    public void Hurt(int victim, int damage)
    {
        var v = this[victim] with { Hp = Math.Max(0, this[victim].Hp - damage) };
        this[victim] = v.Up ? v : v with { Marked = [] };
        if (v.Up)
            return;
        Say(new CombatEvent(victim == 0 ? "Você caiu." : $"{v.Stats.Name} foi limpo.", Victim: victim));
        if (victim == 0)
            State = State with { Outcome = CombatOutcome.Fallen };
        else if (State.Enemies.All(e => !e.Up))
            State = State with { Outcome = CombatOutcome.Cleansed };
    }

    /// <summary>Anda até a casa. Andar 1 casa é o Passo; 2 ou mais, saindo de perto de quem tem a reação, provoca.</summary>
    public void Walk(int actor, GridPos to, int steps)
    {
        if (steps >= 2)
            Provoke(actor);
        if (!this[actor].Up)
            return;
        this[actor] = this[actor] with { Pos = to };
        string who = actor == 0 ? "Você" : this[actor].Stats.Name;
        Say(new CombatEvent(steps == 1 ? $"{who} deu um passo." : $"{who} andou {steps} casas.", actor, To: to));
    }

    /// <summary>O ataque de oportunidade de cada adversário colado que tem a reação e ainda não a gastou.</summary>
    private void Provoke(int mover)
    {
        foreach (int i in Foes(mover))
        {
            var f = this[i];
            if (!f.Stats.Opportunity || f.ReactionUsed || !f.Stats.IsMelee || f.Pos.DistanceTo(this[mover].Pos) > 1 || !this[mover].Up)
                continue;
            this[i] = f with { ReactionUsed = true };
            Strike(i, mover, 0, "aproveita a brecha", reaction: true);
        }
    }

    /// <summary>Os adversários de pé de quem age.</summary>
    private IEnumerable<int> Foes(int actor) =>
        actor > 0 ? [0] : Enumerable.Range(1, State.Enemies.Length).Where(i => this[i].Up);
}

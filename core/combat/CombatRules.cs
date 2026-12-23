using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Collections.Immutable;
using Eras.Core.Content;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>
/// Combate por turno de lado, sem grade: cada um está na Frente ou Atrás do seu lado (decision:grade_no_combate). O
/// jogador tem as ações das regras (3): golpear (no máximo 2 por turno, o 2º com −5), defender (Defesa +2 até o próximo
/// turno dele), trocar de posição (custo pelo peso) e encerrar o turno. Golpe de perto só sai da Frente; o de longe sai
/// de qualquer posição, com −2 se o inimigo está na Frente dele. Golpe: d20 + acerto contra Defesa; o crítico dobra os
/// dados. Aqui a luta é de um contra um, e quem está sozinho está sempre exposto: cobertura, flanco e área entram com a
/// luta em grupo. O inimigo mostra a intenção antes e a cumpre.
/// </summary>
public static class CombatRules
{
    public static CombatState Start(Rules rules, FighterStats player, Row playerRow, FighterStats enemy, Row enemyRow, ulong seed)
    {
        var s = new CombatState(rules, Fighter.Fresh(player, playerRow), Fighter.Fresh(enemy, enemyRow),
            rules.PlayerActions, 0, 0, new Rng(seed, 0), 1, Intent.Approach, CombatOutcome.Ongoing);
        return s with { EnemyIntent = NextIntent(s) };
    }

    public static string IntentText(Intent i) => i switch
    {
        Intent.Bite => "vai morder",
        Intent.Curl => "vai se enroscar",
        _ => "vai para a frente"
    };

    /// <summary>
    /// O custo em ações de trocar de posição: leve (até FreeShiftMaxWeight) tem a 1ª do turno grátis; pesado (a partir de
    /// HeavyWeight) paga 2; o resto paga 1.
    /// </summary>
    public static int ShiftCost(Rules rules, FighterStats f, int shiftsThisTurn) =>
        f.Weight >= rules.HeavyWeight ? 2 : f.Weight <= rules.FreeShiftMaxWeight && shiftsThisTurn == 0 ? 0 : 1;

    public static CombatStep Shift(CombatState s)
    {
        int cost = ShiftCost(s.Rules, s.Player.Stats, s.ShiftsThisTurn);
        if (Refuse(s, cost) is { } no)
            return no;
        var to = s.Player.Row == Row.Front ? Row.Back : Row.Front;
        var n = s with { Player = s.Player with { Row = to }, ActionsLeft = s.ActionsLeft - cost, ShiftsThisTurn = s.ShiftsThisTurn + 1 };
        return Ok(n with { EnemyIntent = NextIntent(n) }, to == Row.Front ? "Você foi para a frente." : "Você foi para trás.");
    }

    /// <summary>O golpe sai desta posição? De perto, só da Frente.</summary>
    public static bool CanStrikeFrom(Fighter f) => f.Stats.Reach == Reach.Ranged || f.Row == Row.Front;

    public static CombatStep Attack(CombatState s)
    {
        int cost = 1;
        if (Refuse(s, cost) is { } no)
            return no;
        if (s.AttacksThisTurn >= s.Rules.MaxAttacksPerTurn)
            return Fail(s, $"Só {s.Rules.MaxAttacksPerTurn} golpes por turno.");
        if (!CanStrikeFrom(s.Player))
            return Fail(s, "De trás, o golpe não alcança: vá para a frente.");
        var log = ImmutableArray.CreateBuilder<string>();
        var (rng, enemy) = Strike(s.Rules, s.Rng, s.Player, s.Enemy, s.AttacksThisTurn, log);
        var n = s with { Rng = rng, Enemy = enemy, ActionsLeft = s.ActionsLeft - cost, AttacksThisTurn = s.AttacksThisTurn + 1 };
        if (enemy.Hp == 0)
        {
            n = n with { Outcome = CombatOutcome.Cleansed };
            log.Add($"{enemy.Stats.Name} foi limpo.");
        }
        return new CombatStep(n, true, log.ToImmutable());
    }

    public static CombatStep Defend(CombatState s)
    {
        if (Refuse(s, 1) is { } no)
            return no;
        if (s.Player.Defending)
            return Fail(s, "Já está defendendo.");
        return Ok(s with { Player = s.Player with { Defending = true }, ActionsLeft = s.ActionsLeft - 1 },
            $"Defendendo: Defesa +{s.Rules.DefendBonus} até o próximo turno.");
    }

    /// <summary>Encerra o turno do jogador: o inimigo age inteiro e volta a vez do jogador, com a nova intenção.</summary>
    public static CombatStep EndTurn(CombatState s)
    {
        if (s.Outcome != CombatOutcome.Ongoing)
            return Fail(s, "A luta acabou.");
        var log = ImmutableArray.CreateBuilder<string>();
        var e = s.Enemy with { Defending = false };   // o enroscar dura até o próximo turno dele
        var p = s.Player;
        var rng = s.Rng;
        int actions = e.Stats.Actions, bites = 0;
        if (s.EnemyIntent == Intent.Curl)
        {
            e = e with { Defending = true, CurlUsed = true };
            log.Add($"{e.Stats.Name} se enroscou: Defesa +{s.Rules.DefendBonus}.");
            actions = 0;
        }
        if (actions > 0 && !CanStrikeFrom(e))
        {
            int cost = ShiftCost(s.Rules, e.Stats, 0);
            if (cost <= actions)
            {
                log.Add($"{e.Stats.Name} vem para a frente.");
                e = e with { Row = Row.Front };
                actions -= cost;
            }
        }
        while (actions > 0 && p.Hp > 0 && bites < s.Rules.MaxAttacksPerTurn && CanStrikeFrom(e))
        {
            log.Add($"{e.Stats.Name} morde.");
            (rng, p) = Strike(s.Rules, rng, e, p, bites, log);
            bites++;
            actions--;
        }
        var n = s with { Enemy = e, Player = p with { Defending = false }, Rng = rng };
        if (p.Hp == 0)
        {
            log.Add("Você caiu.");
            return new CombatStep(n with { Outcome = CombatOutcome.Fallen }, true, log.ToImmutable());
        }
        n = n with { ActionsLeft = s.Rules.PlayerActions, AttacksThisTurn = 0, ShiftsThisTurn = 0, Round = s.Round + 1 };
        n = n with { EnemyIntent = NextIntent(n) };
        log.Add($"Intenção: {e.Stats.Name} {IntentText(n.EnemyIntent)}.");
        return new CombatStep(n, true, log.ToImmutable());
    }

    /// <summary>A intenção do inimigo para o próximo turno, vista do estado atual.</summary>
    public static Intent NextIntent(CombatState s)
    {
        var e = s.Enemy;
        if (!e.CurlUsed && e.Hp * 2 <= e.Stats.MaxHp)
            return Intent.Curl;
        // vem para a frente e ainda morde no mesmo turno, se sobrar ação
        return CanStrikeFrom(e) || e.Stats.Actions > ShiftCost(s.Rules, e.Stats, 0) ? Intent.Bite : Intent.Approach;
    }

    private static (Rng, Fighter) Strike(Rules rules, Rng rng, Fighter atk, Fighter def, int attacksBefore,
        ImmutableArray<string>.Builder log)
    {
        var (nat, r1) = rng.Roll(20);
        int mod = atk.Stats.AttackBonus - (attacksBefore > 0 ? rules.SecondAttackPenalty : 0)
                  - (atk.Stats.Reach == Reach.Ranged && def.Row == Row.Front ? rules.PointBlankPenalty : 0);
        int target = def.Stats.Defense + (def.Defending ? rules.DefendBonus : 0);
        var degree = Check.DegreeOf(nat, mod, target);
        string word = degree switch
        {
            Degree.CritSuccess => "crítico",
            Degree.Success => "acerto",
            Degree.Failure => "erro",
            _ => "erro crítico"
        };
        log.Add($"d20: {nat} {(mod < 0 ? "-" : "+")} {Math.Abs(mod)} = {nat + mod} contra Defesa {target}: {word}");
        if (degree < Degree.Success)
            return (r1, def);
        var (dmg, _, r2) = atk.Stats.Damage.Roll(r1, degree == Degree.CritSuccess ? 2 : 1);
        int hp = Math.Max(0, def.Hp - dmg);
        log.Add($"Dano: {dmg}. {def.Stats.Name}: {hp}/{def.Stats.MaxHp}.");
        return (r2, def with { Hp = hp });
    }

    private static CombatStep? Refuse(CombatState s, int cost)
    {
        if (s.Outcome != CombatOutcome.Ongoing)
            return Fail(s, "A luta acabou.");
        if (s.ActionsLeft < cost)
            return Fail(s, "Sem ações neste turno.");
        return null;
    }

    private static CombatStep Ok(CombatState s, string line) => new(s, true, [line]);

    private static CombatStep Fail(CombatState s, string line) => new(s, false, [line]);
}

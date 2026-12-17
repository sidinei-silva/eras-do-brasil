using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Collections.Immutable;
using Eras.Core.Content;
using Eras.Core.Dice;

namespace Eras.Core.Combat;

/// <summary>
/// Combate em grade, turno por lado. O jogador tem as ações das regras (3): andar (1 ação, até Move casas), golpear
/// (custo da arma; no máximo 2 golpes por turno, o 2º com −5), defender (1 ação: Defesa +2 até o próximo turno dele)
/// e encerrar o turno. Golpe: d20 + acerto contra Defesa; o crítico dobra os dados, a falha erra.
/// O inimigo mostra a intenção antes do turno dele e a cumpre: com metade da vida ou menos se enrosca (uma vez,
/// Defesa +2 até o próximo turno dele, sem atacar); senão chega perto e morde.
/// </summary>
public static class CombatRules
{
    public static CombatState Start(Rules rules, int width, int height, FighterStats player, GridPos playerPos,
        FighterStats enemy, GridPos enemyPos, ulong seed)
    {
        var s = new CombatState(rules, width, height, Fighter.Fresh(player, playerPos), Fighter.Fresh(enemy, enemyPos),
            rules.PlayerActions, 0, new Rng(seed, 0), 1, Intent.Approach, CombatOutcome.Ongoing);
        return s with { EnemyIntent = NextIntent(s) };
    }

    public static string IntentText(Intent i) => i switch
    {
        Intent.Bite => "vai morder",
        Intent.Curl => "vai se enroscar",
        _ => "vai chegar perto"
    };

    public static CombatStep Move(CombatState s, GridPos to)
    {
        if (Refuse(s, 1) is { } no)
            return no;
        int dist = s.Player.Pos.DistanceTo(to);
        if (!s.InGrid(to) || to == s.Enemy.Pos || dist == 0 || dist > s.Player.Stats.Move)
            return Fail(s, "Não dá para andar até lá.");
        return Ok(s with { Player = s.Player with { Pos = to }, ActionsLeft = s.ActionsLeft - 1 },
            $"Andou {dist} {(dist == 1 ? "casa" : "casas")}.");
    }

    public static CombatStep Attack(CombatState s)
    {
        int cost = 1;
        if (Refuse(s, cost) is { } no)
            return no;
        if (s.AttacksThisTurn >= s.Rules.MaxAttacksPerTurn)
            return Fail(s, $"Só {s.Rules.MaxAttacksPerTurn} golpes por turno.");
        if (s.Player.Pos.DistanceTo(s.Enemy.Pos) > s.Player.Stats.Range)
            return Fail(s, "Longe demais para golpear.");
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
        while (actions > 0 && p.Hp > 0)
        {
            if (e.Pos.DistanceTo(p.Pos) <= e.Stats.Range && bites < s.Rules.MaxAttacksPerTurn)
            {
                log.Add($"{e.Stats.Name} morde.");
                (rng, p) = Strike(s.Rules, rng, e, p, bites, log);
                bites++;
            }
            else if (e.Pos.DistanceTo(p.Pos) > e.Stats.Range)
            {
                var to = StepToward(s, e.Pos, p.Pos, e.Stats.Move, e.Stats.Range);
                if (to == e.Pos)
                    break;
                log.Add($"{e.Stats.Name} chega perto.");
                e = e with { Pos = to };
            }
            else
                break;
            actions--;
        }
        var n = s with { Enemy = e, Player = p with { Defending = false }, Rng = rng };
        if (p.Hp == 0)
        {
            log.Add("Você caiu.");
            return new CombatStep(n with { Outcome = CombatOutcome.Fallen }, true, log.ToImmutable());
        }
        n = n with { ActionsLeft = s.Rules.PlayerActions, AttacksThisTurn = 0, Round = s.Round + 1 };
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
        int dist = e.Pos.DistanceTo(s.Player.Pos);
        // chega e morde no mesmo turno se andar (1 ação) e ainda sobrar ação para a mordida
        bool reaches = dist <= e.Stats.Range || (e.Stats.Actions >= 2 && dist - e.Stats.Move <= e.Stats.Range);
        return reaches ? Intent.Bite : Intent.Approach;
    }

    private static (Rng, Fighter) Strike(Rules rules, Rng rng, Fighter atk, Fighter def, int attacksBefore,
        ImmutableArray<string>.Builder log)
    {
        var (nat, r1) = rng.Roll(20);
        int mod = atk.Stats.AttackBonus - (attacksBefore > 0 ? rules.SecondAttackPenalty : 0);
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

    /// <summary>A casa livre mais perto do alvo a até `move` passos, sem passar do alcance que precisa.</summary>
    private static GridPos StepToward(CombatState s, GridPos from, GridPos target, int move, int range)
    {
        var best = from;
        int bestDist = from.DistanceTo(target), bestWalk = 0;
        for (int y = 0; y < s.Height; y++)
            for (int x = 0; x < s.Width; x++)
            {
                var c = new GridPos(x, y);
                int walk = from.DistanceTo(c), d = c.DistanceTo(target);
                if (walk == 0 || walk > move || c == target || d < 1)
                    continue;
                // mais perto do alvo; empate: anda menos (para no alcance, sem dar volta)
                if (d < bestDist || (d == bestDist && walk < bestWalk))
                {
                    best = c;
                    bestDist = d;
                    bestWalk = walk;
                }
            }
        return best;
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eras.Core.Combat;
using Eras.Core.Content;
using Eras.Core.Skills;

namespace Eras.Core.Items;

/// <summary>
/// O que o tocado tem equipado. Na fatia 1, a mão principal e o peitoral. Os números de luta saem daqui: acerto = Força
/// Bruta + bônus do item; dano = dado da arma + Força Bruta; vida = base + HpPerPoint por ponto de Vigor; Defesa da base.
/// Sem arma, o golpe é o soco: 1d2, sem bônus. As habilidades são as do ancestral da arma, até o tier dela.
/// </summary>
public sealed record Loadout(Weapon? MainHand, Armor? Chest = null)
{
    public static readonly Loadout Empty = new(null, null);

    public Loadout Equip(Weapon weapon) => this with { MainHand = weapon };

    public Loadout Equip(Armor armor) => this with { Chest = armor };

    public int ForcaBruta => MainHand?.ForcaBruta ?? 0;

    public int Vigor => Chest?.Vigor ?? 0;

    public FighterStats ToFighter(Rules rules, SkillBook skills, string id, string name)
    {
        var dmg = MainHand?.Damage ?? new DiceExpr(1, 2, 0);
        return new FighterStats(id, name, rules.HpBase + Vigor * rules.HpPerPoint, rules.DefenseBase, ForcaBruta + (MainHand?.ItemBonus ?? 0),
            dmg with { Bonus = dmg.Bonus + ForcaBruta }, rules.PlayerActions, 0, MainHand?.Range ?? 1)
        {
            ForcaBruta = ForcaBruta, Skills = MainHand is { Ancestral: not "" } w ? skills.Default(w.Ancestral, w.Tier) : []
        };
    }
}

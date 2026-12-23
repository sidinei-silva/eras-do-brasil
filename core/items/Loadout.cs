using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eras.Core.Combat;
using Eras.Core.Content;

namespace Eras.Core.Items;

/// <summary>
/// O que o tocado tem equipado. Na fatia 1 só a mão principal. Os números de luta saem daqui: acerto = Força Bruta +
/// bônus do item; dano = dado da arma + Força Bruta; vida e Defesa da base das regras (sem armadura, peso 0).
/// Sem arma, o golpe é o soco: 1d2, sem bônus.
/// </summary>
public sealed record Loadout(Weapon? MainHand)
{
    public static readonly Loadout Empty = new((Weapon?)null);

    public Loadout Equip(Weapon weapon) => this with { MainHand = weapon };

    public int ForcaBruta => MainHand?.ForcaBruta ?? 0;

    public FighterStats ToFighter(Rules rules, string id, string name)
    {
        var dmg = MainHand?.Damage ?? new DiceExpr(1, 2, 0);
        return new FighterStats(id, name, rules.HpBase, rules.DefenseBase, ForcaBruta + (MainHand?.ItemBonus ?? 0),
            dmg with { Bonus = dmg.Bonus + ForcaBruta }, rules.PlayerActions, 0, MainHand?.Reach ?? Reach.Melee);
    }
}

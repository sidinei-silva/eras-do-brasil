using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Eras.Core.Content;

/// <summary>
/// As constantes de regra (data/rules.json). Vida = base + pontos de Vigor e peso × por ponto; Defesa = base + Astúcia.
/// Casas por ação de andar: MoveLight até LightMaxWeight, MoveHeavy a partir de HeavyWeight, MoveMedium no meio.
/// StartFirstColumn e StartLastColumn: onde o jogador pode começar. GatherDc e GatherYield: a coleta (o que rende em
/// cada grau, da falha crítica ao sucesso crítico). Constante de jogo mora em data/, nunca no código.
/// </summary>
public sealed record Rules(int HpBase, int HpPerPoint, int DefenseBase, int LightMaxWeight, int HeavyWeight, int MoveLight,
    int MoveMedium, int MoveHeavy, int PointBlankPenalty, int FlankPenalty, int CoverBonus, int PounceLength, int FieldWidth,
    int FieldHeight, int StartFirstColumn, int StartLastColumn, int PlayerActions, int MaxAttacksPerTurn, int SecondAttackPenalty,
    int DefendBonus, int GatherDc, int[] GatherYield)
{
    public static Rules FromJson(string json) =>
        JsonSerializer.Deserialize<Rules>(json) ?? throw new InvalidDataException("rules.json vazio");
}

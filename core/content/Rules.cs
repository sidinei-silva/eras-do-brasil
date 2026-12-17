using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Eras.Core.Content;

/// <summary>
/// As constantes de regra (data/rules.json). Vida = base + pontos de Vigor e peso × por ponto; Defesa = base + Astúcia;
/// casas por ação = BaseMove (sem armadura). Constante de jogo mora em data/, nunca no código.
/// </summary>
public sealed record Rules(int HpBase, int HpPerPoint, int DefenseBase, int BaseMove, int PlayerActions,
    int MaxAttacksPerTurn, int SecondAttackPenalty, int DefendBonus)
{
    public static Rules FromJson(string json) =>
        JsonSerializer.Deserialize<Rules>(json) ?? throw new InvalidDataException("rules.json vazio");
}

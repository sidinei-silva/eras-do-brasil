#nullable enable
using Eras.Client.Play;

namespace Eras.Client;

/// <summary>
/// A criação de personagem (data/look.json; system:criacao_de_personagem): o nome e, de cada parte da aparência, a
/// variável que guarda a escolha e as cores dela. Views são os quadros de frente, de lado e de costas.
/// </summary>
public sealed record LookConfig(string NameVar, int NameMax, string Question, string[] Names, int[] Views, LookPart[] Parts)
{
    public static LookConfig Load() => Embedded.Json<LookConfig>("data/look.json");
}

/// <summary>Uma parte. Options[i] são as cores da opção i (vazio = as da arte); Swatches[i], a amostra dela na tela.</summary>
public sealed record LookPart(string Name, string Var, int Default, ColorSwap[] Swaps, string[][] Options, string[] Swatches);

/// <summary>
/// A cor From[i] da arte vira a cor To[i] da opção, só entre as linhas MinY e MaxY do quadro: o rosto divide cores com o
/// chapéu e o calçado. OnGear: vale também nas camadas de equipamento, que trazem a mão desenhada.
/// </summary>
public sealed record ColorSwap(string[] From, int[] To, int MinY, int MaxY, bool OnGear = false);

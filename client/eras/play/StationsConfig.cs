#nullable enable
using System.Linq;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Eras.Core.Combat;

namespace Eras.Client.Play;

/// <summary>Um artesão: o evento do mapa que abre a conversa, o que ele faz e a fala dele (NewsLine depois de NewsVar).</summary>
public sealed record CraftingStation(string Event, string Item, bool EquipIfEmptyHand, string Name, string Sprite, string Line, string DoneLine,
    string NewsVar, string NewsLine);

/// <summary>Um tipo de ponto de coleta: o começo da chave dos eventos do mapa e o item que rende.</summary>
public sealed record GatherStation(string EventPrefix, string Item);

/// <summary>Uma peça do cenário da luta: a ficha da arte e o pé dela, em px a partir do canto do campo.</summary>
public sealed record ScenePiece(string Asset, int X, int Y, bool Stands = false);

/// <summary>Um obstáculo do campo: a ficha da arte e a casa.</summary>
public sealed record ObstaclePiece(string Asset, int X, int Y, int Width = 1);

/// <summary>Um inimigo da luta: a ficha, a arte e a casa onde começa.</summary>
public sealed record EnemyPlace(string Enemy, string Sprite, int X, int Y);

/// <summary>
/// Uma luta: o evento que a começa, quem está nela e onde, os obstáculos, a variável marcada na vitória, a linha do
/// resultado e o cenário (Light é a cor da luz do lugar).
/// </summary>
public sealed record CombatStation(string Event, string Place, string WinVar, string Reward, string PlayerSprite,
    int PlayerX, int PlayerY, EnemyPlace[] Enemies, ObstaclePiece[] Obstacles, string Ground, string Light, ScenePiece[] Scene)
{
    /// <summary>A luta pronta para começar, pelas regras do core.</summary>
    public CombatState Begin(PlayState play, ulong seed)
    {
        var (you, hp) = play.Fighter();
        var field = new Field(play.Rules.FieldWidth, play.Rules.FieldHeight, [.. Obstacles.SelectMany(o => Enumerable.Range(o.X, o.Width).Select(x => new GridPos(x, o.Y)))]);
        var enemies = System.Linq.Enumerable.Select(Enemies, e => (play.Content.Enemy(e.Enemy), new GridPos(e.X, e.Y)));
        var s = CombatRules.Start(play.Rules, field, you, new GridPos(PlayerX, PlayerY), enemies, seed);
        return s with { Player = s.Player with { Hp = hp } };
    }
}

/// <summary>
/// Onde o mapa chama as telas do Eras (data/stations.json, embutido): artesãos, coleta e lutas, pelo sinal evento.
/// RiskLow e RiskMedium: a partir de que chance de vitória (%) o risco é baixo ou médio.
/// </summary>
public sealed record StationsConfig(CraftingStation[] Crafting, GatherStation[] Gathering, int RiskLow, int RiskMedium, CombatStation[] Combat)
{
    public static StationsConfig Load() => Embedded.Json<StationsConfig>("data/stations.json");
}

/// <summary>Os dados de data/ embutidos no assembly do client.</summary>
public static class Embedded
{
    public static string Text(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new FileNotFoundException(name + " não foi embutido");
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    public static T Json<T>(string name) => JsonSerializer.Deserialize<T>(Text(name)) ?? throw new InvalidDataException(name + " vazio");
}

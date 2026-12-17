#nullable enable
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace Eras.Client.Play;

/// <summary>Uma bancada: o evento do mapa que a abre e o item que ela fabrica.</summary>
public sealed record CraftingStation(string Event, string Item, bool EquipIfEmptyHand);

/// <summary>Uma luta: o evento que a começa, o inimigo, a grade, onde cada um começa e a variável marcada na vitória.</summary>
public sealed record CombatStation(string Event, string Enemy, int Width, int Height, int PlayerX, int PlayerY,
    int EnemyX, int EnemyY, string WinVar, string PlayerSprite, int PlayerFrame, string EnemySprite, int EnemyFrame);

/// <summary>Onde o mapa chama as telas do Eras (data/stations.json, embutido): bancadas e lutas, pelo sinal evento.</summary>
public sealed record StationsConfig(CraftingStation[] Crafting, CombatStation[] Combat)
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

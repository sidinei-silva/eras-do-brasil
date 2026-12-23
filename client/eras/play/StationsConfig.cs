#nullable enable
using System.IO;
using System.Reflection;
using System.Text.Json;
using Eras.Core.Combat;

namespace Eras.Client.Play;

/// <summary>Uma bancada: o evento do mapa que a abre e o item que ela fabrica.</summary>
public sealed record CraftingStation(string Event, string Item, bool EquipIfEmptyHand);

/// <summary>Uma peça do cenário da luta: a ficha da arte e o pé dela no campo, em pixels da arte. Stands: fica em
/// pé (projeta sombra e vai para o fundo, mais escura).</summary>
public sealed record ScenePiece(string Asset, int X, int Y, bool Stands = false);

/// <summary>
/// Uma luta: o evento que a começa, o inimigo, a posição em que cada um começa, a variável marcada na vitória e o
/// cenário da janela (o campo tem 560×220 na tela; Zoom amplia a arte;
/// Light é a cor da luz do lugar). Reward é a
/// linha do resultado. AllowShift desliga a troca de posição, que
/// a primeira luta não ensina.
/// </summary>
public sealed record CombatStation(string Event, string Enemy, string Place, Row PlayerRow, Row EnemyRow, bool AllowShift,
    string WinVar, string PlayerSprite, int[] PlayerFrames, string EnemySprite, int[] EnemyFrames, int Zoom, string Ground, string Light, string Reward,
    ScenePiece[] Scene);

/// <summary>
/// Onde o mapa chama as telas do Eras (data/stations.json, embutido): fabricação e lutas, pelo sinal evento. RiskLow e
/// RiskMedium: a partir de que chance de vitória (%) o risco é baixo ou médio.
/// </summary>
public sealed record StationsConfig(CraftingStation[] Crafting, int RiskLow, int RiskMedium, CombatStation[] Combat)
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

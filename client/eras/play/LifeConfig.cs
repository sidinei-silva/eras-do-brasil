#nullable enable
using System.Linq;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// A vida do mapa (data/life.json; system:mundo_vivo): quem anda por ele e as conversas. Hold: perto disso (px) a pessoa
/// espera o jogador; Hear: a distância em que fala com ele; Seconds: quanto dura uma fala; Chatter: a pausa entre conversas.
/// When é uma variável do jogo ("" vale sempre); entre várias opções, vale a última que couber.
/// </summary>
public sealed record LifeConfig(float Hold, float Hear, float Seconds, float Chatter, LifePerson[] People, LifeChat[] Chats)
{
    public static LifeConfig Load() => Embedded.Json<LifeConfig>("data/life.json");
}

/// <summary>Uma pessoa: o objeto do mapa que ela move, o que veste (só o corpo do tocado), as rotinas e as falas.</summary>
public sealed record LifePerson(string Object, float Speed, string[] Gear, int[] Look, LifeRoutine[] Routines, LifeLines[] Lines);

/// <summary>Uma volta: as paradas, na ordem, sem fim. A rotina só troca quando a volta termina.</summary>
public sealed record LifeRoutine(string When, LifeStop[] Stops);

/// <summary>Uma parada: o caminho até ela (pontos em px do mapa), quanto fica e para onde olha.</summary>
public sealed record LifeStop(int[][] Path, float Seconds, string Facing)
{
    public Vector2[] Points => [.. Path.Select(p => new Vector2(p[0], p[1]))];
}

/// <summary>O que a pessoa diz ao jogador, uma fala por encontro.</summary>
public sealed record LifeLines(string When, string[] Text);

/// <summary>Uma conversa entre pessoas paradas perto uma da outra: [quem, fala] em cada linha.</summary>
public sealed record LifeChat(string When, string[][] Lines);

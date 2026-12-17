#nullable enable
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Eras.Client;

/// <summary>
/// As peças do kit de interface (fichas asset com folha de sprite no pacote do jogo), lidas pela ponte Jogo:
/// cada quadro da folha vira uma textura. Guarda o que já leu.
/// </summary>
public sealed class UiKit
{
    private readonly Node _jogo;
    private readonly Dictionary<string, Texture2D[]> _cache = new();

    public UiKit(Node jogo) => _jogo = jogo;

    /// <summary>Os quadros da folha da ficha (vazio se não houver).</summary>
    public Texture2D[] Frames(string reference)
    {
        if (_cache.TryGetValue(reference, out var hit))
            return hit;
        var frames = Load(reference);
        _cache[reference] = frames;
        return frames;
    }

    /// <summary>Um quadro da folha, ou null.</summary>
    public Texture2D? Frame(string reference, int index = 0)
    {
        var f = Frames(reference);
        return index < f.Length ? f[index] : null;
    }

    private Texture2D[] Load(string reference)
    {
        var ficha = _jogo.Call("ficha", reference).AsGodotDictionary();
        if (!ficha.TryGetValue("sprite", out var sv))
            return [];
        var sprite = sv.AsGodotDictionary();
        var png = Bytes(sprite.TryGetValue("image", out var i) ? i.AsString() : "");
        var img = new Image();
        if (png.Length == 0 || img.LoadPngFromBuffer(png) != Error.Ok)
            return [];
        var sheet = ImageTexture.CreateFromImage(img);
        var data = Bytes(sprite.TryGetValue("data", out var d) ? d.AsString() : "");
        var rects = new List<Rect2>();
        if (data.Length > 0)
        {
            using var doc = JsonDocument.Parse(data);
            if (doc.RootElement.TryGetProperty("frames", out var frames))
            {
                IEnumerable<JsonElement> list = frames.ValueKind == JsonValueKind.Array
                    ? frames.EnumerateArray()
                    : EnumerateValues(frames);
                foreach (var f in list)
                {
                    var r = f.GetProperty("frame");
                    rects.Add(new Rect2(r.GetProperty("x").GetInt32(), r.GetProperty("y").GetInt32(),
                        r.GetProperty("w").GetInt32(), r.GetProperty("h").GetInt32()));
                }
            }
        }
        if (rects.Count == 0)
            return [sheet];
        var outFrames = new Texture2D[rects.Count];
        for (int k = 0; k < rects.Count; k++)
            outFrames[k] = new AtlasTexture { Atlas = sheet, Region = rects[k] };
        return outFrames;
    }

    private static IEnumerable<JsonElement> EnumerateValues(JsonElement obj)
    {
        foreach (var p in obj.EnumerateObject())
            yield return p.Value;
    }

    private byte[] Bytes(string path) => path == "" ? [] : _jogo.Call("arquivo", path).AsByteArray();
}

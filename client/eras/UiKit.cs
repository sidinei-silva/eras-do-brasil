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
    private readonly Dictionary<string, Sheet?> _sheets = new();
    private readonly Dictionary<string, Texture2D[]> _dressed = new();

    private sealed record Sheet(Image Image, List<Rect2> Rects, Dictionary<string, Clip> Clips);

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

    /// <summary>Uma animação da folha pelo nome da tag, ou null se a folha não tiver.</summary>
    public Clip? Clip(string reference, string tag) => Read(reference)?.Clips.GetValueOrDefault(tag);

    /// <summary>Um quadro da folha, ou null.</summary>
    public Texture2D? Frame(string reference, int index = 0)
    {
        var f = Frames(reference);
        return index < f.Length ? f[index] : null;
    }

    /// <summary>
    /// Um quadro do corpo com as cores e as camadas de equipamento da roupa. As folhas têm os mesmos quadros; camada sem
    /// arte é pulada.
    /// </summary>
    public Texture2D? Dressed(string body, Outfit outfit, int index)
    {
        var key = body + "+" + outfit.Key;
        if (!_dressed.TryGetValue(key, out var frames))
        {
            var atlas = DressedSheet(body, outfit);
            frames = atlas == null ? [] : Cut(atlas, Read(body)!.Rects);
            _dressed[key] = frames;
        }
        return index < frames.Length ? frames[index] : null;
    }

    /// <summary>A folha inteira do corpo vestido, ou null se o corpo não tiver folha.</summary>
    public Texture2D? DressedSheet(string body, Outfit outfit)
    {
        if (Read(body) is not { } b)
            return null;
        var img = (Image)b.Image.Duplicate();
        int height = b.Rects.Count > 0 ? (int)b.Rects[0].Size.Y : img.GetHeight();
        outfit.Paint(img, gear: false, height);
        foreach (var w in outfit.Layers)
        {
            if (Read(w) is not { } layer || layer.Image.GetSize() != img.GetSize())
                continue;
            var over = (Image)layer.Image.Duplicate();
            outfit.Paint(over, gear: true, height);
            img.BlendRect(over, new Rect2I(Vector2I.Zero, img.GetSize()), Vector2I.Zero);
        }
        return ImageTexture.CreateFromImage(img);
    }

    private static Texture2D[] Cut(Texture2D atlas, List<Rect2> rects)
    {
        if (rects.Count == 0)
            return [atlas];
        var frames = new Texture2D[rects.Count];
        for (int k = 0; k < rects.Count; k++)
            frames[k] = new AtlasTexture { Atlas = atlas, Region = rects[k] };
        return frames;
    }

    private Texture2D[] Load(string reference) =>
        Read(reference) is { } s ? Cut(ImageTexture.CreateFromImage(s.Image), s.Rects) : [];

    private Sheet? Read(string reference)
    {
        if (!_sheets.TryGetValue(reference, out var s))
            _sheets[reference] = s = ReadSheet(reference);
        return s;
    }

    private Sheet? ReadSheet(string reference)
    {
        var ficha = _jogo.Call("ficha", reference).AsGodotDictionary();
        if (!ficha.TryGetValue("sprite", out var sv))
            return null;
        var sprite = sv.AsGodotDictionary();
        var png = Bytes(sprite.TryGetValue("image", out var i) ? i.AsString() : "");
        var img = new Image();
        if (png.Length == 0 || img.LoadPngFromBuffer(png) != Error.Ok)
            return null;
        img.Convert(Image.Format.Rgba8);
        var data = Bytes(sprite.TryGetValue("data", out var d) ? d.AsString() : "");
        var rects = new List<Rect2>();
        var clips = new Dictionary<string, Clip>();
        var seconds = new List<float>();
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
                    seconds.Add(f.TryGetProperty("duration", out var ms) ? ms.GetInt32() / 1000f : 0.1f);
                }
            }
            if (doc.RootElement.TryGetProperty("meta", out var meta) && meta.TryGetProperty("frameTags", out var tags))
                foreach (var t in tags.EnumerateArray())
                {
                    int from = t.GetProperty("from").GetInt32(), count = t.GetProperty("to").GetInt32() - from + 1;
                    clips[t.GetProperty("name").GetString()!] = new Clip(from, seconds.GetRange(from, count).ToArray());
                }
        }
        return new Sheet(img, rects, clips);
    }

    private static IEnumerable<JsonElement> EnumerateValues(JsonElement obj)
    {
        foreach (var p in obj.EnumerateObject())
            yield return p.Value;
    }

    private byte[] Bytes(string path) => path == "" ? [] : _jogo.Call("arquivo", path).AsByteArray();
}

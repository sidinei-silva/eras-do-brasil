using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Collections.Immutable;
using System.Text.Json;
using Eras.Core.Combat;
using Eras.Core.Items;

namespace Eras.Core.Content;

/// <summary>
/// Lê do conteúdo exportado pela IDE (fichas.json: { tipo: [ { id, name, fields } ] }) a receita e os números da arma
/// e do inimigo. A regra é código; o número é dado da ficha.
/// </summary>
public sealed class ContentReader
{
    private readonly JsonElement _root;

    public ContentReader(string fichasJson)
    {
        _root = JsonDocument.Parse(fichasJson).RootElement.Clone();
    }

    public Recipe Recipe(string itemId)
    {
        var fields = Fields("item", itemId);
        var list = ImmutableArray.CreateBuilder<ItemStack>();
        foreach (var r in fields.GetProperty("recipe").EnumerateArray())
            list.Add(new ItemStack(Bare(r.GetProperty("item").GetString()!), r.GetProperty("amount").GetInt32()));
        return new Recipe(itemId, list.ToImmutable());
    }

    public Weapon Weapon(string itemId)
    {
        var e = Entity("item", itemId);
        var s = e.GetProperty("fields").GetProperty("stats");
        return new Weapon(itemId, e.GetProperty("name").GetString()!, DiceExpr.Parse(s.GetProperty("dano").GetString()!),
            RangeOf(s), Int(s, "custo_golpe", 1), Int(s, "forca_bruta", 0), Int(s, "bonus_item", 0),
            s.TryGetProperty("ancestral", out var a) ? Bare(a.GetString()!) : "", Int(s, "tier", 0));
    }

    public Armor Armor(string itemId)
    {
        var e = Entity("item", itemId);
        return new Armor(itemId, e.GetProperty("name").GetString()!, Int(e.GetProperty("fields").GetProperty("stats"), "vigor", 0));
    }

    public FighterStats Enemy(string enemyId)
    {
        var e = Entity("enemy", enemyId);
        var s = e.GetProperty("fields").GetProperty("stats");
        return new FighterStats(enemyId, e.GetProperty("name").GetString()!, Int(s, "hp", 1), Int(s, "defesa", 10),
            Int(s, "ataque", 0), DiceExpr.Parse(s.GetProperty("dano").GetString()!), Int(s, "acoes", 2),
            Int(s, "peso", 0), RangeOf(s), Int(s, "oportunidade", 0) > 0, Int(s, "perseguir", 0) > 0,
            Int(s, "enrosca", 0) > 0, s.TryGetProperty("bote", out var b) && b.ValueKind == JsonValueKind.String ? DiceExpr.Parse(b.GetString()!) : null);
    }

    private JsonElement Entity(string type, string id)
    {
        foreach (var e in _root.GetProperty(type).EnumerateArray())
            if (e.GetProperty("id").GetString() == id)
                return e;
        throw new KeyNotFoundException($"{type}:{id} não está no conteúdo");
    }

    private JsonElement Fields(string type, string id) => Entity(type, id).GetProperty("fields");

    /// <summary>stats.alcance da ficha: "perto" (padrão), "lanca" ou "longe", em casas.</summary>
    private static int RangeOf(JsonElement stats) =>
        (stats.TryGetProperty("alcance", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "perto") switch
        {
            "longe" => 6,
            "lanca" => 2,
            _ => 1
        };

    private static int Int(JsonElement o, string name, int fallback) =>
        o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : fallback;

    private static string Bare(string reference) => reference.Contains(':') ? reference[(reference.IndexOf(':') + 1)..] : reference;
}

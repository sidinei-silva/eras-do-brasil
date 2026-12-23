#nullable enable
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Eras.Client.Hud;
using Eras.Core.Combat;
using Eras.Core.Content;
using Eras.Core.Items;
using Eras.Core.Skills;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// A partida vista pelo core: lê das variáveis do jogo da IDE o inventário, a arma e a vida, e escreve de volta.
/// As regras (data/rules.json) e as fichas (fichas.json do pacote) vêm daqui.
/// </summary>
public sealed class PlayState
{
    private readonly Node _jogo;
    private readonly HudConfig _hud;
    private ContentReader? _content;

    public Rules Rules { get; } = Rules.FromJson(Embedded.Text("data/rules.json"));

    public SkillBook Skills { get; } = SkillBook.FromJson(Embedded.Text("data/skills.json"));

    public PlayState(Node jogo, HudConfig hud)
    {
        _jogo = jogo;
        _hud = hud;
    }

    public ContentReader Content => _content ??= new ContentReader(Encoding.UTF8.GetString(_jogo.Call("arquivo", "fichas.json").AsByteArray()));

    public Inventory ReadInventory()
    {
        var b = ImmutableDictionary.CreateBuilder<string, int>();
        foreach (var id in _hud.Items)
        {
            int n = (int)Num(_hud.ItemVarPrefix + id);
            if (n > 0)
                b[id] = n;
        }
        return new Inventory(b.ToImmutable());
    }

    public void WriteInventory(Inventory inv)
    {
        foreach (var id in _hud.Items)
            _jogo.Call("mudar_variavel", _hud.ItemVarPrefix + id, inv.Count(id));
    }

    public string Weapon
    {
        get => _jogo.Call("variavel", _hud.Weapon).AsString();
        set => _jogo.Call("mudar_variavel", _hud.Weapon, value);
    }

    public string Armor
    {
        get => _jogo.Call("variavel", _hud.Armor).AsString();
        set => _jogo.Call("mudar_variavel", _hud.Armor, value);
    }

    public Loadout Loadout => new(Weapon == "" ? null : Content.Weapon(Weapon), Armor == "" ? null : Content.Armor(Armor));

    public LookConfig Look { get; } = LookConfig.Load();

    /// <summary>O nome dado na criação ("" em jogo salvo antes dela).</summary>
    public string Name => _jogo.Call("variavel", Look.NameVar).AsString();

    /// <summary>As cores escolhidas e as camadas vestidas: armadura, depois arma.</summary>
    public Outfit Worn => new([.. new[] { Armor, Weapon }.Where(id => id != "").Select(id => _hud.WornPrefix + id)], Look,
        [.. Look.Parts.Select(Pick)]);

    /// <summary>A opção escolhida da parte. Jogo salvo sem a variável, ou com opção que saiu, fica com a da arte.</summary>
    private int Pick(LookPart part)
    {
        var v = _jogo.Call("variavel", part.Var);
        int i = v.VariantType is Variant.Type.Int or Variant.Type.Float ? v.AsInt32() : part.Default;
        return i >= 0 && i < part.Options.Length ? i : part.Default;
    }

    /// <summary>Grava o que saiu da criação de personagem.</summary>
    public void SetLook(string name, int[] picks)
    {
        _jogo.Call("mudar_variavel", Look.NameVar, name);
        for (int i = 0; i < picks.Length; i++)
            _jogo.Call("mudar_variavel", Look.Parts[i].Var, picks[i]);
    }

    /// <summary>Põe ou tira a peça da mão ou do corpo, e acerta a vida máxima. Vida cheia continua cheia.</summary>
    public void Equip(string item, bool on)
    {
        bool full = Life >= Num(_hud.LifeMax);
        if (Kind(item) == "weapon")
            Weapon = on ? item : "";
        else
            Armor = on ? item : "";
        int max = Loadout.ToFighter(Rules, Skills, "tocado", "Você").MaxHp;
        _jogo.Call("mudar_variavel", _hud.LifeMax, max);
        Life = full ? max : System.Math.Min(Life, max);
    }

    public bool IsEquipped(string item) => item != "" && (item == Weapon || item == Armor);

    /// <summary>"weapon", "armor" ou "collectible", da ficha do item.</summary>
    public string Kind(string id) => Field(id, "kind");

    /// <summary>O texto para o jogador: o efeito da arma e da armadura; do material, para que serve.</summary>
    public string Describe(string id) => Kind(id) is "weapon" or "armor" ? Field(id, "effect")
        : _jogo.Call("ficha", "item:" + id).AsGodotDictionary().TryGetValue("summary", out var s) ? s.AsString() : "";

    private string Field(string id, string key)
    {
        var f = _jogo.Call("ficha", "item:" + id).AsGodotDictionary();
        return f.TryGetValue("fields", out var v) && v.AsGodotDictionary().TryGetValue(key, out var x) ? x.AsString() : "";
    }

    public int Life
    {
        get => (int)Num(_hud.Life);
        set => _jogo.Call("mudar_variavel", _hud.Life, value);
    }

    /// <summary>O tocado pronto para lutar, com a vida que sobrou.</summary>
    public (FighterStats stats, int hp) Fighter()
    {
        var f = Loadout.ToFighter(Rules, Skills, "tocado", "Você");
        int life = Life;
        return (f, life > 0 && life < f.MaxHp ? life : f.MaxHp);
    }

    public string ItemName(string id)
    {
        var f = _jogo.Call("ficha", "item:" + id).AsGodotDictionary();
        return f.TryGetValue("name", out var n) ? n.AsString() : id;
    }

    private double Num(string name)
    {
        var v = _jogo.Call("variavel", name);
        return v.VariantType is Variant.Type.Int or Variant.Type.Float ? v.AsDouble() : 0;
    }
}

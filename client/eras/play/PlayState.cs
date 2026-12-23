#nullable enable
using System.Collections.Immutable;
using System.Text;
using Eras.Client.Hud;
using Eras.Core.Combat;
using Eras.Core.Content;
using Eras.Core.Items;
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

    public Loadout Loadout => Weapon == "" ? Loadout.Empty : Loadout.Empty.Equip(Content.Weapon(Weapon));

    public int Life
    {
        get => (int)Num(_hud.Life);
        set => _jogo.Call("mudar_variavel", _hud.Life, value);
    }

    /// <summary>O tocado pronto para lutar, com a vida que sobrou.</summary>
    public (FighterStats stats, int hp) Fighter()
    {
        var f = Loadout.ToFighter(Rules, "tocado", "Você");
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

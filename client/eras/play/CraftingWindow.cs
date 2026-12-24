#nullable enable
using System;
using Eras.Client.Hud;
using Eras.Core.Items;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// A encomenda ao artesão (decision:open_onde_fabricar): a fala dele, a receita do item (da ficha), o que se tem de cada material e o botão Mandar fazer, que chama
/// o core (Crafting) e grava o inventário de volta. A arma feita vai para a mão se ela estiver vazia. Esc fecha.
/// </summary>
public partial class CraftingWindow : Control
{
    private readonly PlayState _play;
    private readonly CraftingStation _station;
    private readonly UiKit _kit;
    private readonly HudConfig _hud;
    private readonly Action<string> _log;
    private readonly Node _jogo;
    private VBoxContainer _rows = null!;
    private Button _craft = null!;
    private Label _status = null!, _speech = null!;

    public CraftingWindow(Node jogo, PlayState play, CraftingStation station, UiKit kit, HudConfig hud, Action<string> log)
    {
        _jogo = jogo;
        _play = play;
        _station = station;
        _kit = kit;
        _hud = hud;
        _log = log;
    }

    public string Speech => _speech.Text;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = new Color(ErasTheme.Ink, 0.5f) });
        const int w = 260, h = 176;
        var panel = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        panel.Position = new Vector2((640 - w) / 2, (360 - h) / 2);
        panel.Size = new Vector2(w, h);
        AddChild(panel);
        var title = new Label { Text = _station.Name, Position = new Vector2(76, 8) };
        title.AddThemeColorOverride("font_color", ErasTheme.Gold);
        panel.AddChild(title);
        panel.AddChild(new TextureRect { Texture = _kit.Frame(_station.Sprite), Position = new Vector2(6, 0), MouseFilter = MouseFilterEnum.Ignore });
        _speech = new Label { Text = _jogo.Call("variavel", _station.NewsVar).AsBool() ? _station.NewsLine : _station.Line, Position = new Vector2(76, 24), CustomMinimumSize = new Vector2(w - 88, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _speech.AddThemeFontSizeOverride("font_size", 9);
        panel.AddChild(_speech);
        _speech.Size = new Vector2(w - 88, 36);

        var result = new HBoxContainer { Position = new Vector2(12, 60) };
        result.AddChild(Icon(_station.Item));
        var rName = new Label { Text = _play.ItemName(_station.Item), VerticalAlignment = VerticalAlignment.Center };
        result.AddChild(rName);
        panel.AddChild(result);

        _rows = new VBoxContainer { Position = new Vector2(12, 84), Size = new Vector2(w - 24, 60) };
        _rows.AddThemeConstantOverride("separation", 0);
        panel.AddChild(_rows);

        _status = new Label { Position = new Vector2(12, h - 40), Size = new Vector2(w - 24, 12) };
        _status.AddThemeFontSizeOverride("font_size", 9);
        panel.AddChild(_status);

        var buttons = new HBoxContainer { Position = new Vector2(12, h - 26), Size = new Vector2(w - 24, 18) };
        buttons.AddThemeConstantOverride("separation", 6);
        _craft = new Button { Text = "Mandar fazer", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _craft.Pressed += Craft;
        var close = new Button { Text = "Sair", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        close.Pressed += QueueFree;
        buttons.AddChild(_craft);
        buttons.AddChild(close);
        panel.AddChild(buttons);
        Refresh();
        (_craft.Disabled ? close : _craft).CallDeferred(Control.MethodName.GrabFocus);
        Freeze(true);
    }

    public override void _ExitTree() => Freeze(false);

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            QueueFree();
        }
    }

    private void Refresh()
    {
        foreach (var c in _rows.GetChildren())
            c.QueueFree();
        var inv = _play.ReadInventory();
        var recipe = _play.Content.Recipe(_station.Item);
        bool all = true;
        foreach (var ing in recipe.Ingredients)
        {
            int have = inv.Count(ing.Item);
            bool ok = have >= ing.Amount;
            all &= ok;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            var icon = Icon(ing.Item);
            icon.CustomMinimumSize = new Vector2(16, 16);
            icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            row.AddChild(icon);
            var name = new Label { Text = _play.ItemName(ing.Item), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            name.AddThemeFontSizeOverride("font_size", 9);
            row.AddChild(name);
            var count = new Label { Text = $"{have}/{ing.Amount}" };
            count.AddThemeFontSizeOverride("font_size", 9);
            count.AddThemeColorOverride("font_color", ok ? ErasTheme.Text : ErasTheme.Warn);
            row.AddChild(count);
            _rows.AddChild(row);
        }
        _craft.Disabled = !all;
        _status.Text = all ? "Ele tem prática: com o material, sai sempre." : "Falta material.";
        _status.AddThemeColorOverride("font_color", ErasTheme.Dim);
    }

    public void Craft()
    {
        var r = Crafting.Craft(_play.ReadInventory(), _play.Content.Recipe(_station.Item), _play.ItemName(_station.Item));
        _log(r.Log);
        if (r.Ok)
        {
            Sound.Play("fabrica");
            _play.WriteInventory(r.Inventory);
            _speech.Text = _station.DoneLine;
            if (_station.EquipIfEmptyHand && _play.Weapon == "")
            {
                _play.Weapon = _station.Item;
                _log("Na mão: " + _play.ItemName(_station.Item));
            }
        }
        _status.Text = r.Log;
        Refresh();
        _status.Text = r.Log;
    }

    private TextureRect Icon(string item) =>
        new() { Texture = _kit.Frame(_hud.IconPrefix + item), MouseFilter = MouseFilterEnum.Ignore };

    private void Freeze(bool on) => GetTree().Paused = on;   // o mapa para; as telas do Eras rodam (ProcessMode Always)
}

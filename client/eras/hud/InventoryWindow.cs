#nullable enable
using System.Collections.Generic;
using System.Linq;
using Eras.Client.Play;
using Godot;

namespace Eras.Client.Hud;

/// <summary>
/// Personagem e mochila (tecla I): à esquerda o boneco vestido, as peças equipadas e os números que saem delas; à direita
/// os itens, com a descrição do escolhido e o botão de equipar. Trava o mapa enquanto está aberta; as setas escolhem, Enter equipa,
/// I ou Esc fecham.
/// </summary>
public partial class InventoryWindow : Control
{
    private const int Slot = 28, BagColumns = 6;
    private const int IdleFrame = 0;   // o corpo parado, de frente

    private readonly PlayState _play;
    private readonly HudConfig _cfg;
    private readonly UiKit _kit;
    private Control _content = null!;
    private string _selected = "";

    public InventoryWindow(PlayState play, HudConfig cfg, UiKit kit)
    {
        _play = play;
        _cfg = cfg;
        _kit = kit;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = new Color(ErasTheme.Ink, 0.5f) });
        var panel = ErasTheme.Panel9(_kit.Frame(_cfg.Panel), _cfg.PanelMargin);
        panel.Position = new Vector2(70, 34);
        panel.Size = new Vector2(500, 292);
        AddChild(panel);
        _content = new Control { Position = panel.Position, Size = panel.Size, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_content);
        _selected = Bag().Select(i => i.id).FirstOrDefault("");
        Rebuild();
        GetTree().Paused = true;   // o mapa para; as telas do Eras rodam (ProcessMode Always)
    }

    public override void _ExitTree() => GetTree().Paused = false;

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k)
            return;
        if (k.Keycode is Key.I or Key.Escape)
            QueueFree();
        else if (k.Keycode is Key.Left or Key.Right or Key.Up or Key.Down)
            Move(k.Keycode switch { Key.Left => -1, Key.Right => 1, Key.Up => -BagColumns, _ => BagColumns });
        else if (k.Keycode is Key.Enter && CanEquip(_selected))
            Equip(_selected, !_play.IsEquipped(_selected));
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>As setas andam pelos itens da mochila, dando a volta; de uma peça equipada, vão para o primeiro.</summary>
    private void Move(int step)
    {
        var ids = Bag().Select(i => i.id).ToList();
        if (ids.Count == 0)
            return;
        int at = ids.IndexOf(_selected);
        if (at >= 0 && Mathf.Abs(step) > 1 && (at + step < 0 || at + step >= ids.Count))
            return;   // não há linha acima ou abaixo
        _selected = ids[at < 0 ? 0 : Mathf.PosMod(at + step, ids.Count)];
        Rebuild();
    }

    /// <summary>O que está na mochila: o que se carrega, menos a unidade equipada.</summary>
    private IEnumerable<(string id, int count)> Bag()
    {
        var inv = _play.ReadInventory();
        return _cfg.Items.Select(id => (id, inv.Count(id) - (_play.IsEquipped(id) ? 1 : 0))).Where(i => i.Item2 > 0);
    }

    /// <summary>Teste: escolhe o item e equipa, como o botão.</summary>
    public void Try(string id)
    {
        if (CanEquip(id))
            Equip(id, !_play.IsEquipped(id));
    }

    private bool CanEquip(string id) => id != "" && _play.Kind(id) is "weapon" or "armor";

    private void Equip(string id, bool on)
    {
        _play.Equip(id, on);
        _selected = id;
        Rebuild();
    }

    private void Rebuild()
    {
        foreach (var c in _content.GetChildren())
            c.QueueFree();
        Text(16, 10, 240, _play.Name == "" ? "Personagem" : _play.Name, ErasTheme.Gold, 12);
        Text(282, 10, 100, "Mochila", ErasTheme.Gold, 12);
        Text(375, 11, 100, "Fechar (Esc)", ErasTheme.Dim, 9).HorizontalAlignment = HorizontalAlignment.Right;
        Line(268, 12, 1, 266);
        Character();
        Numbers();
        Items();
        Details();
    }

    private void Character()
    {
        if (_kit.Dressed(_cfg.Body, _play.Worn, IdleFrame) is { } body)
            _content.AddChild(new TextureRect
            {
                Texture = body, Position = new Vector2(56, 30), Size = new Vector2(128, 128), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore
            });
        Worn(20, 38, "Capacete", "");
        Worn(20, 82, "Peitoral", _play.Armor);
        Worn(20, 126, "Botas", "");
        Worn(192, 38, "Mão principal", _play.Weapon);
        Worn(192, 82, "Mão secundária", "");
    }

    private void Worn(float x, float y, string name, string item)
    {
        var cell = Cell(x, y, item, 1);
        cell.TooltipText = item == "" ? "" : _play.ItemName(item);
        Text(x - 26, y + Slot, 80, name, ErasTheme.Dim, 8).HorizontalAlignment = HorizontalAlignment.Center;
    }

    private void Numbers()
    {
        var gear = _play.Loadout;
        var (f, hp) = _play.Fighter();
        Line(16, 174, 240, 1);
        Number(20, "Vida", $"{hp}/{f.MaxHp}");
        Number(102, "Defesa", f.Defense.ToString());
        Number(184, "Dano", f.Damage.ToString());
        (string name, int value)[] all = [("Força Bruta", gear.ForcaBruta), ("Astúcia", 0), ("Vigor", gear.Vigor), ("Conhecimento", 0), ("Sabedoria Ancestral", 0), ("Presença", 0)];
        for (int i = 0; i < all.Length; i++)
        {
            float x = 20 + i % 2 * 122, y = 200 + i / 2 * 16;
            Text(x, y, 100, all[i].name, all[i].value > 0 ? ErasTheme.Text : ErasTheme.Dim, 9);
            Text(x + 76, y, 30, all[i].value.ToString(), all[i].value > 0 ? ErasTheme.Gold : ErasTheme.Dim, 9).HorizontalAlignment = HorizontalAlignment.Right;
        }
        Text(20, 256, 240, "Clique numa peça para ver ou tirar.", ErasTheme.Dim, 9);
    }

    private void Number(float x, string name, string value)
    {
        var l = Text(x, 180, 80, name, ErasTheme.Text, 9);
        Text(x + l.GetThemeFont("font").GetStringSize(name + " ", fontSize: 9).X, 180, 60, value, ErasTheme.Gold, 9);
    }

    private void Items()
    {
        const int cols = BagColumns, step = 33;
        var items = Bag().ToList();
        for (int i = 0; i < _cfg.BagSlots; i++)
        {
            var (id, count) = i < items.Count ? items[i] : ("", 0);
            Cell(282 + i % cols * step, 38 + i / cols * step, id, count);
        }
    }

    private void Details()
    {
        Line(282, 144, 193, 1);
        if (_selected == "")
        {
            Text(282, 154, 193, "A mochila está vazia.", ErasTheme.Dim, 9);
            return;
        }
        string kind = _play.Kind(_selected);
        Cell(282, 154, _selected, 1, marked: false);
        Text(318, 153, 157, _play.ItemName(_selected), ErasTheme.Gold, 11);
        Text(318, 168, 157, kind switch { "weapon" => "Arma", "armor" => "Armadura", _ => "Material" }, ErasTheme.Dim, 9);
        var body = Text(282, 190, 193, _play.Describe(_selected), ErasTheme.Text, 9);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.SetDeferred(Control.PropertyName.Size, new Vector2(193, 50));   // a largura mínima só cai no quadro seguinte
        if (!CanEquip(_selected))
            return;
        bool on = _play.IsEquipped(_selected);
        string item = _selected;
        var b = new Button { Text = on ? "Tirar (Enter)" : "Equipar (Enter)", Position = new Vector2(282, 255), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", 9);
        b.Pressed += () => Equip(item, !on);
        _content.AddChild(b);
        b.Size = new Vector2(100, 20);   // depois do tema: antes, a fonte padrão estica o botão
    }

    /// <summary>Um espaço com o item; clicar escolhe. O escolhido leva a moldura dourada.</summary>
    private TextureRect Cell(float x, float y, string id, int count, bool marked = true)
    {
        var cell = new TextureRect { Texture = _kit.Frame(_cfg.ItemSlot), Position = new Vector2(x, y) };
        _content.AddChild(cell);
        if (id == "")
            return cell;
        cell.AddChild(new TextureRect { Texture = _kit.Frame(_cfg.IconPrefix + id), Position = new Vector2(2, 2), MouseFilter = MouseFilterEnum.Ignore });
        if (count > 1)
        {
            var n = Text(14, 15, 12, count.ToString(), ErasTheme.Text, 8, cell);
            n.HorizontalAlignment = HorizontalAlignment.Right;
            n.AddThemeColorOverride("font_outline_color", ErasTheme.Ink);
            n.AddThemeConstantOverride("outline_size", 3);
        }
        if (marked && id == _selected)
            cell.AddChild(new ReferenceRect { EditorOnly = false, BorderColor = ErasTheme.Gold, BorderWidth = 1, Size = new Vector2(Slot, Slot), MouseFilter = MouseFilterEnum.Ignore });
        cell.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                return;
            _selected = id;
            Rebuild();
        };
        return cell;
    }

    private void Line(float x, float y, float w, float h) =>
        _content.AddChild(new ColorRect { Color = ErasTheme.Border, Position = new Vector2(x, y), Size = new Vector2(w, h), MouseFilter = MouseFilterEnum.Ignore });

    private Label Text(float x, float y, float width, string text, Color color, int size, Control? parent = null)
    {
        var l = new Label { Text = text, Position = new Vector2(x, y), MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        (parent ?? _content).AddChild(l);
        l.Size = new Vector2(width, 12);
        return l;
    }
}

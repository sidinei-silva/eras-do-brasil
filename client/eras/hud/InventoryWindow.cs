#nullable enable
using Godot;

namespace Eras.Client.Hud;

/// <summary>
/// O inventário (tecla I): os itens do jogo com ícone e quantidade, lidos das variáveis do jogo da IDE, e a arma na
/// mão. Abre por cima do mapa e trava o jogador enquanto está aberto; I ou Esc fecham.
/// </summary>
public partial class InventoryWindow : Control
{
    private readonly Node _jogo;
    private readonly HudConfig _cfg;
    private readonly UiKit _kit;

    public InventoryWindow(Node jogo, HudConfig cfg, UiKit kit)
    {
        _jogo = jogo;
        _cfg = cfg;
        _kit = kit;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = new Color(ErasTheme.Ink, 0.5f) });
        const int cols = 5, slot = 28, gap = 4;
        int rows = (_cfg.Items.Length + cols - 1) / cols;
        int w = cols * slot + (cols - 1) * gap + 24, h = 24 + rows * (slot + gap) + 30;
        var panel = ErasTheme.Panel9(_kit.Frame(_cfg.Panel), _cfg.PanelMargin);
        panel.Position = new Vector2((640 - w) / 2, (360 - h) / 2);
        panel.Size = new Vector2(w, h);
        AddChild(panel);
        var title = new Label { Text = "Inventário", Position = new Vector2(12, 6) };
        title.AddThemeColorOverride("font_color", ErasTheme.Gold);
        panel.AddChild(title);
        var name = new Label { Position = new Vector2(12, h - 24), Size = new Vector2(w - 24, 12) };
        name.AddThemeFontSizeOverride("font_size", 9);
        panel.AddChild(name);
        for (int i = 0; i < _cfg.Items.Length; i++)
        {
            var id = _cfg.Items[i];
            var count = Count(id);
            var pos = new Vector2(12 + (i % cols) * (slot + gap), 24 + (i / cols) * (slot + gap));
            var cell = new TextureRect { Texture = _kit.Frame(_cfg.ItemSlot), Position = pos, FocusMode = FocusModeEnum.All };
            panel.AddChild(cell);
            var mark = new Panel { Size = new Vector2(slot, slot), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            mark.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                DrawCenter = false, BorderColor = ErasTheme.Gold, BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1
            });
            cell.FocusEntered += () => mark.Visible = true;
            cell.FocusExited += () => mark.Visible = false;
            cell.MouseEntered += cell.GrabFocus;
            if (count > 0)   // espaço sem o item fica vazio
                cell.AddChild(new TextureRect { Texture = _kit.Frame(_cfg.IconPrefix + id), Position = new Vector2(2, 2), MouseFilter = MouseFilterEnum.Ignore });
            cell.AddChild(mark);
            if (count > 0)
            {
                var n = new Label { Text = count.ToString(), Position = new Vector2(14, 14), Size = new Vector2(12, 12), HorizontalAlignment = HorizontalAlignment.Right };
                n.AddThemeFontSizeOverride("font_size", 8);
                n.AddThemeColorOverride("font_outline_color", ErasTheme.Ink);
                n.AddThemeConstantOverride("outline_size", 3);
                cell.AddChild(n);
            }
            var itemName = ItemName(id);
            var label = count > 0 ? $"{itemName} · {count}" : "";
            cell.FocusEntered += () => name.Text = label;
            if (i == 0)
                cell.CallDeferred(Control.MethodName.GrabFocus);
        }
        var weapon = _jogo.Call("variavel", _cfg.Weapon).AsString();
        var hand = new Label { Text = "Na mão: " + (weapon == "" ? "nada" : ItemName(weapon)), Position = new Vector2(12, h - 13) };
        hand.AddThemeFontSizeOverride("font_size", 9);
        hand.AddThemeColorOverride("font_color", ErasTheme.Dim);
        panel.AddChild(hand);
        SetPlayerFrozen(true);
    }

    public override void _ExitTree() => SetPlayerFrozen(false);

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k && k.Keycode is Key.I or Key.Escape)
        {
            GetViewport().SetInputAsHandled();
            QueueFree();
        }
    }

    private void SetPlayerFrozen(bool on) => GetTree().Paused = on;   // o mapa para; as telas do Eras rodam (ProcessMode Always)

    private int Count(string id)
    {
        var v = _jogo.Call("variavel", _cfg.ItemVarPrefix + id);
        return v.VariantType is Variant.Type.Int or Variant.Type.Float ? (int)v.AsDouble() : 0;
    }

    private string ItemName(string id)
    {
        var f = _jogo.Call("ficha", "item:" + id).AsGodotDictionary();
        return f.TryGetValue("name", out var n) ? n.AsString() : id;
    }
}

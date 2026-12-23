#nullable enable
using Godot;

namespace Eras.Client.Hud;

/// <summary>
/// O HUD andando no mapa: vida e Dom (canto superior esquerdo), o passo da missão (canto superior direito), o registro
/// (canto inferior esquerdo) e o botão da mochila. Não tem barra de habilidade nem de ferramenta: elas só existem na
/// janela da luta. Lê o jogo da IDE pela ponte Jogo algumas vezes por segundo.
/// </summary>
public partial class HudView : Control
{
    private const float BarInnerLeft = 3, BarInnerWidth = 58, BarInnerTop = 3, BarInnerHeight = 4;

    private readonly Node _jogo;
    private readonly HudConfig _cfg;
    private readonly UiKit _kit;
    private ColorRect _lifeEmpty = null!, _domEmpty = null!;
    private Label _lifeText = null!, _domText = null!, _questName = null!, _questStep = null!;
    private Control _quest = null!, _bag = null!;
    private double _tick;

    public GameLog Log { get; private set; } = null!;

    /// <summary>O botão da mochila foi apertado.</summary>
    public event System.Action? BagPressed;

    public HudView(Node jogo, HudConfig cfg, UiKit kit)
    {
        _jogo = jogo;
        _cfg = cfg;
        _kit = kit;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Theme = ErasTheme.Build();

        (_lifeEmpty, _lifeText) = AddBar(new Vector2(8, 8), "Vida", 0);
        (_domEmpty, _domText) = AddBar(new Vector2(8, 22), "Dom", 1);

        _quest = new Control { Position = new Vector2(640 - 8 - 190, 8), Size = new Vector2(190, 40), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_quest);
        _quest.AddChild(new TextureRect { Texture = _kit.Frame(_cfg.QuestMark), Position = new Vector2(-2, -3) });
        _questName = SmallLabel(new Vector2(14, 0), 190 - 14, ErasTheme.Gold, 9);
        _questStep = SmallLabel(new Vector2(14, 12), 190 - 14, ErasTheme.Text, 9);
        _questStep.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _quest.AddChild(_questName);
        _quest.AddChild(_questStep);

        // os menus: só o que se abre andando (habilidade é da luta: decision:habilidades_so_na_luta)
        var bag = new TextureButton
        {
            TextureNormal = _kit.Frame(_cfg.ItemSlot), FocusMode = FocusModeEnum.None, TooltipText = "Personagem e mochila (I)",
        };
        var slot = bag.TextureNormal?.GetSize() ?? new Vector2(28, 28);
        bag.Position = new Vector2(640 - 8, 360 - 8) - slot;
        bag.Pressed += () => BagPressed?.Invoke();
        var icon = new TextureRect { Texture = _kit.Frame(_cfg.BagIcon), MouseFilter = MouseFilterEnum.Ignore };
        icon.Position = ((slot - (icon.Texture?.GetSize() ?? Vector2.Zero)) / 2).Round();
        bag.AddChild(icon);
        // a tecla numa plaquinha, por cima do canto do espaço
        var key = SmallLabel(new Vector2(-6, -7), 14, ErasTheme.Gold, 9);
        key.Text = "I";
        key.HorizontalAlignment = HorizontalAlignment.Center;
        key.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = ErasTheme.Panel, BorderColor = ErasTheme.Dim, BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1 });
        bag.AddChild(key);
        key.SetDeferred(Control.PropertyName.Size, new Vector2(14, 13));   // o Label nasce com a altura da fonte padrão
        AddChild(bag);
        _bag = bag;

        Log = new GameLog(_cfg.LogLines, _cfg.LogSeconds) { Position = new Vector2(8, 220), Size = new Vector2(200, 100) };
        AddChild(Log);
        Refresh();
    }

    public override void _Process(double delta)
    {
        // a caixa de conversa cobre a mochila e o registro: eles somem, e o registro espera ela fechar para contar o tempo
        bool walking = _jogo.Call("livre").AsBool();
        _bag.Visible = Log.Visible = walking;
        Log.ProcessMode = walking ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        _tick += delta;
        if (_tick < 0.25)
            return;
        _tick = 0;
        Refresh();
    }

    public void Refresh()
    {
        SetBar(_lifeEmpty, _lifeText, Num(_cfg.Life), Num(_cfg.LifeMax));
        SetBar(_domEmpty, _domText, Num(_cfg.Dom), Num(_cfg.DomMax));

        var quests = _jogo.Call("missoes_ativas").AsGodotArray();
        _quest.Visible = quests.Count > 0;
        if (quests.Count > 0)
        {
            var q = quests[0].AsGodotDictionary();
            _questName.Text = q["nome"].AsString();
            var steps = q["passos"].AsGodotArray();
            _questStep.Text = steps.Count > 0 ? steps[0].AsGodotDictionary()["titulo"].AsString() : "";
        }
    }

    private (ColorRect empty, Label text) AddBar(Vector2 pos, string name, int frame)
    {
        var label = SmallLabel(pos + new Vector2(0, 0), 28, ErasTheme.Text, 9);
        label.Text = name;
        AddChild(label);
        var barPos = pos + new Vector2(28, 1);
        AddChild(new TextureRect { Texture = _kit.Frame(_cfg.Bar, frame), Position = barPos, MouseFilter = MouseFilterEnum.Ignore });
        var empty = new ColorRect
        {
            Color = ErasTheme.Ink, Position = barPos + new Vector2(BarInnerLeft + BarInnerWidth, BarInnerTop),
            Size = new Vector2(0, BarInnerHeight), MouseFilter = MouseFilterEnum.Ignore
        };
        empty.SetMeta("end", barPos.X + BarInnerLeft + BarInnerWidth);   // a parte vazia cresce da direita para a esquerda
        AddChild(empty);
        var value = SmallLabel(barPos + new Vector2(68, -1), 60, ErasTheme.Text, 9);
        AddChild(value);
        return (empty, value);
    }

    private static void SetBar(ColorRect empty, Label text, double value, double max)
    {
        var frac = max > 0 ? Mathf.Clamp(value / max, 0, 1) : 0;
        var w = Mathf.Round(BarInnerWidth * (1 - (float)frac));
        float end = (float)empty.GetMeta("end").AsDouble();
        empty.Size = new Vector2(w, BarInnerHeight);
        empty.Position = new Vector2(end - w, empty.Position.Y);
        text.Text = max > 0 ? $"{value:0}/{max:0}" : "—";
    }

    private static Label SmallLabel(Vector2 pos, float width, Color color, int size)
    {
        var l = new Label { Position = pos, Size = new Vector2(width, 12), MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", ErasTheme.Ink);
        l.AddThemeConstantOverride("outline_size", 3);
        return l;
    }

    private double Num(string name)
    {
        var v = _jogo.Call("variavel", name);
        return v.VariantType is Variant.Type.Int or Variant.Type.Float ? v.AsDouble() : 0;
    }
}

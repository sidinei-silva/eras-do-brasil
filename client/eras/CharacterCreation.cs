#nullable enable
using System;
using System.Linq;
using Eras.Client.Hud;
using Eras.Client.Play;
using Godot;

namespace Eras.Client;

/// <summary>
/// "E quem é você?" (system:criacao_de_personagem), entre o Novo jogo e o acordar na Travessia: o nome e as cores do
/// corpo, sem origem, classe ou pontos. Devolve as escolhas em <see cref="Done"/>. Teclado: cima e baixo
/// mudam de linha, os lados mudam a cor, Enter confirma, R sorteia, Q e E giram, Esc volta ao menu; na linha do nome, as
/// letras e os lados são do texto.
/// </summary>
public partial class CharacterCreation : Control
{
    private const int Swatch = 24, RowTop = 82, RowStep = 41, LabelX = 298, PickX = 370;

    public event Action<string, int[]>? Done;
    public event Action? Cancelled;

    private readonly LookConfig _look;
    private readonly HudConfig _hud;
    private readonly UiKit _kit;
    private readonly int[] _picks;
    private readonly ColorRect[][] _frames;
    private LineEdit _name = null!;
    private TextureRect _body = null!;
    private Button _wake = null!;
    private readonly Label[] _labels;
    private int _view, _row;   // linha 0 é o nome; as outras, as partes

    public CharacterCreation(LookConfig look, HudConfig hud, UiKit kit)
    {
        _look = look;
        _hud = hud;
        _kit = kit;
        _picks = [.. look.Parts.Select(p => p.Default)];
        _labels = new Label[look.Parts.Length + 1];
        _frames = [.. look.Parts.Select(p => new ColorRect[p.Options.Length])];
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = ErasTheme.Ink });
        var q = Text(0, 26, 640, _look.Question, ErasTheme.Gold, 20);
        q.HorizontalAlignment = HorizontalAlignment.Center;
        Panel(50, 66, 214, 228);
        Panel(284, 66, 306, 228);
        Preview();
        _labels[0] = Text(LabelX, RowTop + 4, 70, "Nome", ErasTheme.Text, 11);
        _name = new LineEdit { Position = new Vector2(PickX, RowTop), MaxLength = _look.NameMax, PlaceholderText = "Seu nome" };
        _name.AddThemeStyleboxOverride("normal", Box(ErasTheme.Panel, ErasTheme.SlotBorder));
        _name.AddThemeStyleboxOverride("focus", Box(new Color(ErasTheme.Panel, 0), ErasTheme.Gold));
        _name.AddThemeColorOverride("font_color", ErasTheme.Text);
        _name.AddThemeColorOverride("font_placeholder_color", ErasTheme.Dim);
        _name.TextChanged += _ => Refresh();
        _name.FocusEntered += () => Select(0);
        AddChild(_name);
        _name.Size = new Vector2(166, Swatch);
        for (int p = 0; p < _look.Parts.Length; p++)
            Row(p);
        Btn(50, 306, 100, "Voltar (Esc)", () => Cancelled?.Invoke());
        Btn(284, 306, 100, "Sortear (R)", Shuffle);
        _wake = Btn(450, 306, 140, "Acordar (Enter)", Confirm);
        Refresh();
        _name.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Preview()
    {
        AddChild(new ColorRect { Color = new Color("#85644a"), Position = new Vector2(60, 76), Size = new Vector2(194, 186) });
        _body = new TextureRect
        {
            Position = new Vector2(29, 32), Size = new Vector2(256, 256), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore
        };
        // o quadro tem folga em volta do boneco: o recorte não deixa ele sair do fundo
        var clip = new Control { Position = new Vector2(60, 76), Size = new Vector2(194, 186), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(clip);
        _body.Position -= clip.Position;
        clip.AddChild(_body);
        Btn(60, 268, 60, "< (Q)", () => Turn(-1));
        Btn(194, 268, 60, "(E) >", () => Turn(1));
        Text(120, 270, 74, "Girar", ErasTheme.Text, 10).HorizontalAlignment = HorizontalAlignment.Center;
    }

    private void Row(int part)
    {
        var p = _look.Parts[part];
        float y = RowTop + RowStep * (part + 1);
        _labels[part + 1] = Text(LabelX, y + 4, 70, p.Name, ErasTheme.Text, 11);
        for (int i = 0; i < p.Options.Length; i++)
        {
            int pick = i;
            var b = new Button { Position = new Vector2(PickX + i * 32, y), FocusMode = FocusModeEnum.None };
            foreach (var state in new[] { "normal", "hover", "pressed" })
                b.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
            AddChild(b);
            b.Size = new Vector2(Swatch, Swatch);
            Fill(b, 0, ErasTheme.SlotBorder, out _frames[part][i]);
            Fill(b, 2, ErasTheme.Panel, out _);
            Fill(b, 4, new Color("#" + p.Swatches[i]), out _);
            b.Pressed += () =>
            {
                _picks[part] = pick;
                Select(part + 1);
            };
        }
    }

    private static void Fill(Control parent, int inset, Color color, out ColorRect rect)
    {
        rect = new ColorRect
        {
            Color = color, Position = new Vector2(inset, inset), Size = new Vector2(Swatch - inset * 2, Swatch - inset * 2), MouseFilter = MouseFilterEnum.Ignore
        };
        parent.AddChild(rect);
    }

    /// <summary>Vai para a linha: o nome recebe as letras; nas outras, os lados mudam a cor.</summary>
    private void Select(int row)
    {
        _row = row;
        if (row > 0)
            _name.ReleaseFocus();
        else if (!_name.HasFocus())
            _name.GrabFocus();
        Refresh();
    }

    /// <summary>Acerta o boneco, a linha acesa, as molduras das cores escolhidas e o botão, que espera um nome.</summary>
    private void Refresh()
    {
        _body.Texture = _kit.Dressed(_hud.Body, new Outfit([], _look, _picks), _look.Views[_view % _look.Views.Length]);
        for (int p = 0; p < _frames.Length; p++)
            for (int i = 0; i < _frames[p].Length; i++)
                _frames[p][i].Color = i == _picks[p] ? ErasTheme.Gold : ErasTheme.SlotBorder;
        for (int r = 0; r < _labels.Length; r++)
            _labels[r].AddThemeColorOverride("font_color", r == _row ? ErasTheme.Gold : ErasTheme.Text);
        _wake.Disabled = _name.Text.Trim() == "";
    }

    private void Turn(int step)
    {
        _view = (_view + step + _look.Views.Length) % _look.Views.Length;
        Refresh();
    }

    public void Shuffle()
    {
        _name.Text = _look.Names[GD.RandRange(0, _look.Names.Length - 1)];
        for (int p = 0; p < _picks.Length; p++)
            _picks[p] = GD.RandRange(0, _look.Parts[p].Options.Length - 1);
        Refresh();
    }

    /// <summary>Teste: preenche como o jogador ("Nome,2,0,0,0").</summary>
    public void Fill(string choices)
    {
        var c = choices.Split(',');
        _name.Text = c[0];
        for (int p = 0; p < _picks.Length && p + 1 < c.Length; p++)
            _picks[p] = int.Parse(c[p + 1]);
        Refresh();
    }

    public void Confirm()
    {
        if (!_wake.Disabled)
            Done?.Invoke(_name.Text.Trim(), _picks);
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k)
            return;
        bool typing = _row == 0;
        if (k.Keycode == Key.Escape)
            Cancelled?.Invoke();
        else if (k.Keycode is Key.Enter or Key.KpEnter)
        {
            if (_wake.Disabled)
                Select(0);   // falta o nome
            Confirm();
        }
        else if (k.Keycode is Key.Up or Key.Down)
            Select(Mathf.PosMod(_row + (k.Keycode == Key.Down ? 1 : -1), _labels.Length));
        else if (k.Keycode is Key.Left or Key.Right && !typing)
        {
            int n = _look.Parts[_row - 1].Options.Length;
            _picks[_row - 1] = Mathf.PosMod(_picks[_row - 1] + (k.Keycode == Key.Right ? 1 : -1), n);
            Refresh();
        }
        else if (k.Keycode == Key.R && !typing)
            Shuffle();
        else if (k.Keycode == Key.Q && !typing)
            Turn(-1);
        else if (k.Keycode == Key.E && !typing)
            Turn(1);
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    private void Panel(float x, float y, float w, float h)
    {
        var panel = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        panel.Position = new Vector2(x, y);
        AddChild(panel);
        panel.Size = new Vector2(w, h);
    }

    private Button Btn(float x, float y, float w, string text, Action press)
    {
        var b = new Button { Text = text, Position = new Vector2(x, y), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", 10);
        b.Pressed += press;
        AddChild(b);
        b.Size = new Vector2(w, 20);
        return b;
    }

    private Label Text(float x, float y, float w, string text, Color color, int size)
    {
        var l = new Label { Text = text, Position = new Vector2(x, y), MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        AddChild(l);
        l.Size = new Vector2(w, 14);
        return l;
    }

    private static StyleBoxFlat Box(Color bg, Color border)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = border, ContentMarginLeft = 6, ContentMarginRight = 6 };
        s.SetBorderWidthAll(1);
        return s;
    }
}

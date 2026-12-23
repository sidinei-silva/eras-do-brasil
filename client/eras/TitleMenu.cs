#nullable enable
using System;
using Godot;
using Array = Godot.Collections.Array;
using Dictionary = Godot.Collections.Dictionary;

namespace Eras.Client;

/// <summary>
/// O menu inicial do Eras (o título próprio, no lugar do título do jogo da IDE): fundo da abertura parado e escurecido,
/// nome do jogo e os botões Novo jogo, Continuar (só com jogo salvo), Carregar, Opções e Sair. Teclado e mouse.
/// Novo jogo abre a criação de personagem; carregar passa pela ponte Jogo. A partida é do jogo da IDE.
/// </summary>
public partial class TitleMenu : Control
{
    private readonly Node _jogo;
    private readonly OpeningConfig _cfg;
    private readonly Texture2D? _background;
    private readonly Action _newGame;
    private VBoxContainer _main = null!;
    private Control? _sub;

    public TitleMenu(Node jogo, OpeningConfig cfg, Texture2D? background, Action newGame)
    {
        _jogo = jogo;
        _cfg = cfg;
        _background = background;
        _newGame = newGame;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = ErasTheme.Ink });
        if (_background != null)
            ErasTheme.Place(this, new TextureRect
            {
                Texture = _background, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Modulate = new Color(0.62f, 0.6f, 0.6f)
            });
        // a faixa escura da direita, que começa em degradê (o quadro some aos poucos)
        var fade = new Gradient();
        fade.SetColor(0, new Color(ErasTheme.Ink, 0f));
        fade.SetColor(1, new Color(ErasTheme.Ink, 0.8f));
        fade.SetOffset(1, 0.35f);
        ErasTheme.Place(this, new TextureRect
        {
            Texture = new GradientTexture2D { Gradient = fade, Width = 64, Height = 4 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale
        }, left: 0.48f);
        _main = Column();
        var title = new Label { Text = _cfg.Title, HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 22);
        title.AddThemeColorOverride("font_color", ErasTheme.Gold);
        _main.AddChild(title);
        _main.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });
        var novo = Btn(_main, "Novo jogo", () => Start(_newGame));
        var saves = (Array)_jogo.Call("jogos_salvos");
        if (saves.Count > 0)
        {
            var recent = Latest(saves);
            Btn(_main, "Continuar", () => Start(() => _jogo.Call("carregar", recent["slot"].AsString())));
        }
        Btn(_main, "Carregar", () => ShowLoad(saves)).Disabled = saves.Count == 0;
        Btn(_main, "Opções", ShowOptions);
        Btn(_main, "Sair", () => GetTree().Quit());
        (saves.Count > 0 ? (Button)_main.GetChild(3) : novo).CallDeferred(Control.MethodName.GrabFocus);
    }

    private VBoxContainer Column()
    {
        var box = ErasTheme.Place(this, new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, left: 0.6f);
        box.OffsetLeft = 28;
        box.OffsetRight = -28;
        box.AddThemeConstantOverride("separation", 6);
        return box;
    }

    private static Button Btn(Container parent, string text, Action onPress)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 20) };
        b.Pressed += onPress;
        parent.AddChild(b);
        return b;
    }

    private void Start(Action go)
    {
        QueueFree();
        go();
    }

    private static Dictionary Latest(Array saves)
    {
        var best = (Dictionary)saves[0];
        foreach (Dictionary s in saves)
            if (string.CompareOrdinal(s["quando"].AsString(), best["quando"].AsString()) > 0)
                best = s;
        return best;
    }

    private VBoxContainer OpenSub(string heading)
    {
        _main.Visible = false;
        var box = Column();
        _sub = box;
        var h = new Label { Text = heading, HorizontalAlignment = HorizontalAlignment.Center };
        h.AddThemeColorOverride("font_color", ErasTheme.Gold);
        box.AddChild(h);
        return box;
    }

    private void CloseSub()
    {
        _sub?.QueueFree();
        _sub = null;
        _main.Visible = true;
        ((Button)_main.GetChild(2)).GrabFocus();
    }

    private void ShowLoad(Array saves)
    {
        var box = OpenSub("Carregar");
        Button? first = null;
        foreach (Dictionary s in saves)
        {
            string slot = s["slot"].AsString();
            string where = s.TryGetValue("mapa_nome", out var m) && m.AsString() != "" ? m.AsString() : "espaço " + slot;
            string when = s["quando"].AsString().Replace("T", " ");
            when = when.Length > 16 ? when[..16] : when;
            var b = Btn(box, $"{slot}. {where}  ·  {when}", () => Start(() => _jogo.Call("carregar", slot)));
            first ??= b;
        }
        var back = Btn(box, "Voltar", CloseSub);
        (first ?? back).CallDeferred(Control.MethodName.GrabFocus);
    }

    private void ShowOptions()
    {
        var box = OpenSub("Opções");
        var vol = new Label { Text = "Volume" };
        box.AddChild(vol);
        var slider = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = Options.Volume, CustomMinimumSize = new Vector2(0, 14) };
        slider.ValueChanged += v => Options.SetVolume((int)v);
        box.AddChild(slider);
        var full = new CheckBox { Text = "Tela cheia", ButtonPressed = Options.Fullscreen };
        full.Toggled += on => Options.SetFullscreen(on);
        box.AddChild(full);
        Btn(box, "Voltar", CloseSub);
        slider.CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_sub != null && e.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            CloseSub();
        }
    }
}

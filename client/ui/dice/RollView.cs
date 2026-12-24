#nullable enable
using System.Collections.Immutable;
using System.Threading.Tasks;
using Eras.Core.Dice;
using Godot;

namespace Eras.Client;

/// <summary>
/// O painel da rolagem (184×240): o d20 gira e para no natural, embaixo a conta contra a Defesa ou a CD, o grau e, se
/// acertou, os dados de dano. Toda ação com chance passa por aqui: no Eras tudo se resolve no dado. Só mostra: quem rola é
/// o core.
/// </summary>
public partial class RollView : Control
{
    public static readonly Vector2 ViewSize = new(184, 240);

    private const int DieScale = 2, DiePixels = 48;

    private readonly float _spin;
    private D20 _d20 = null!;
    private Label _title = null!, _sum = null!, _target = null!, _degree = null!, _result = null!;
    private Control _dice = null!;

    public RollView(float spinSeconds) => _spin = spinSeconds;

    public override void _Ready()
    {
        Size = ViewSize;
        MouseFilter = MouseFilterEnum.Ignore;
        _title = Line(4, 10, ErasTheme.Gold);
        _d20 = GD.Load<PackedScene>("res://ui/dice/D20.tscn").Instantiate<D20>();
        _d20.SpinSeconds = _spin;
        _d20.Scale = Vector2.One * DieScale;
        _d20.Position = new Vector2((ViewSize.X - 64 * DieScale) / 2, 6);
        AddChild(_d20);
        _sum = Line(120, 14, ErasTheme.Text);
        _target = Line(138, 9, ErasTheme.Text);
        _degree = Line(152, 14, ErasTheme.Text);
        _dice = new Control { Position = new Vector2(0, 172), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_dice);
        _result = Line(221, 14, ErasTheme.Text);
        Idle();
    }

    /// <summary>Sem rolagem: o dado parado.</summary>
    public void Idle(string title = "")
    {
        Clear(title);
        _d20.GetNode<Label>("Number").Text = "";
        _d20.Modulate = new Color(1, 1, 1, 0.35f);
    }

    /// <summary>Um teste contra CD: gira o d20, mostra a conta e o grau.</summary>
    public Task ShowCheck(string title, CheckRoll roll) =>
        Show(title, roll, "CD", ["Falha crítica", "Falha", "Sucesso", "Sucesso crítico"], false);

    /// <summary>Um golpe contra a Defesa. Acerto em você sai na cor de perigo, e erro, na de coisa boa.</summary>
    public Task ShowAttack(string title, CheckRoll roll, bool againstYou) =>
        Show(title, roll, "Defesa", ["Erro crítico", "Errou", "Acertou", "Acerto crítico"], againstYou);

    private async Task Show(string title, CheckRoll roll, string against, string[] words, bool badForYou)
    {
        Clear(title);
        _d20.Modulate = Colors.White;
        _d20.ShowResult(roll.Natural);
        Sound.Play("dado_rola", 0.05f);
        await ToSignal(_d20, D20.SignalName.FinishedRoll);
        Sound.Play("dado_para");
        _sum.Text = roll.Sum;
        _target.Text = $"contra {against} {roll.Target}";
        _degree.Text = words[(int)roll.Degree];
        var color = (roll.Degree >= Degree.Success, badForYou) switch
        {
            (true, false) => roll.Degree == Degree.CritSuccess ? ErasTheme.Gold : ErasTheme.Good,
            (true, true) => ErasTheme.Life,
            (false, false) => ErasTheme.Warn,
            _ => ErasTheme.Good
        };
        _degree.AddThemeColorOverride("font_color", color);
    }

    /// <summary>Os dados de dano com o que saiu em cada um, e o total. O crítico dobra o total.</summary>
    public void ShowDamage(ImmutableArray<int> dice, int total, int sides, bool doubled = false)
    {
        float step = Mathf.Min(DiePixels, (ViewSize.X - DiePixels) / Mathf.Max(1, dice.Length - 1));
        float x = (ViewSize.X - DiePixels - step * (dice.Length - 1)) / 2;
        // a arte do dado e o canto do número na face da frente; dado sem arte própria usa o d6
        var (art, face) = sides switch
        {
            4 => ("ui_d4", new Vector2(10, 21)),
            8 => ("ui_d8", new Vector2(14, 14)),
            _ => ("ui_d6_ref_sheet", new Vector2(9, 18))
        };
        var sheet = GD.Load<Texture2D>($"res://assets/ui/{art}.png");
        foreach (int value in dice)
        {
            _dice.AddChild(new TextureRect { Texture = new AtlasTexture { Atlas = sheet, Region = new Rect2(0, 0, DiePixels, DiePixels) }, Position = new Vector2(x, 0), MouseFilter = MouseFilterEnum.Ignore });
            var n = Text(14, ErasTheme.Text);
            n.Text = value.ToString();
            n.Position = new Vector2(x, 0) + face;
            n.Size = new Vector2(21, 20);
            _dice.AddChild(n);
            x += step;
        }
        _result.Text = doubled ? $"{total / 2} x 2 = Dano {total}" : $"Dano {total}";
    }

    /// <summary>A linha de baixo: o que o teste rendeu.</summary>
    public void ShowResult(string text)
    {
        _result.Position = new Vector2(0, 178);   // sem dado de dano no meio
        _result.Text = text;
    }

    /// <summary>Limpa tudo para a próxima rolagem.</summary>
    public void Clear(string title)
    {
        _title.Text = title;
        _sum.Text = _target.Text = _degree.Text = _result.Text = "";
        foreach (var c in _dice.GetChildren())
            c.QueueFree();
    }

    private Label Line(float y, int size, Color color)
    {
        var l = Text(size, color);
        l.Position = new Vector2(0, y);
        l.Size = new Vector2(ViewSize.X, size + 4);
        AddChild(l);
        return l;
    }

    private static Label Text(int size, Color color)
    {
        var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", ErasTheme.Ink);
        l.AddThemeConstantOverride("outline_size", 3);
        return l;
    }
}

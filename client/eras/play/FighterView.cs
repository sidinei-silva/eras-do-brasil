#nullable enable
using Eras.Core.Combat;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// Um lutador no campo: a arte com a sombra, a vida embaixo e, no inimigo, a intenção em cima. A origem é o canto da casa
/// (40×40); o pé fica a 4 px da base dela. Só mostra.
/// </summary>
public partial class FighterView : Control
{
    private const int Cell = CombatField.Cell, BarWidth = 36, BarHeight = 8;
    private static readonly Vector2 Foot = new(32, 56);   // o pé no quadro 64×64

    private readonly UiKit _kit;
    private readonly string _sprite;
    private readonly Outfit _worn;
    private readonly int[] _frames;
    private readonly bool _enemy;
    private TextureRect _art = null!;
    private Sprite2D _shadow = null!;
    private ColorRect _life = null!;
    private Label _hpText = null!, _intent = null!;
    private Control _bar = null!;
    private int _hp, _max;
    private double _clock;

    public FighterView(UiKit kit, string sprite, int[] frames, bool enemy, Outfit? worn = null)
    {
        _kit = kit;
        _sprite = sprite;
        _frames = frames;
        _enemy = enemy;
        _worn = worn ?? Outfit.None;
    }

    public override void _Ready()
    {
        Size = new Vector2(Cell, Cell);
        MouseFilter = MouseFilterEnum.Ignore;
        var feet = new Vector2(Cell / 2f, Cell - 4);
        var tex = _kit.Dressed(_sprite, _worn, _frames[0]);
        _shadow = CombatField.Cast(tex, feet, Foot, _enemy);
        AddChild(_shadow);
        _art = new TextureRect { Texture = tex, FlipH = _enemy, Position = feet - Foot, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_art);
        _bar = new Control { Position = new Vector2((Cell - BarWidth) / 2f, Cell - 3), Size = new Vector2(BarWidth, BarHeight), MouseFilter = MouseFilterEnum.Ignore };
        _bar.ZIndex = 15;   // a cabeça de quem está na casa de baixo não cobre a vida
        AddChild(_bar);
        _bar.AddChild(new ColorRect { Color = ErasTheme.Ink, Size = _bar.Size, MouseFilter = MouseFilterEnum.Ignore });
        _life = new ColorRect { Color = ErasTheme.Life, Position = Vector2.One, MouseFilter = MouseFilterEnum.Ignore };
        _bar.AddChild(_life);
        _hpText = CombatField.Text(8, ErasTheme.Text, BarWidth);
        _hpText.Position = new Vector2(0, -3);
        _bar.AddChild(_hpText);
        _intent = CombatField.Text(8, ErasTheme.Gold, 0);
        _intent.ZIndex = 20;
        _intent.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = new Color(ErasTheme.Ink, 0.85f), BorderColor = ErasTheme.Warn, BorderWidthLeft = 1, BorderWidthRight = 1,
            BorderWidthTop = 1, BorderWidthBottom = 1, ContentMarginLeft = 3, ContentMarginRight = 3
        });
        _intent.Visible = false;
        AddChild(_intent);
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        _art.Texture = _kit.Dressed(_sprite, _worn, _frames[(int)(_clock / 0.5) % _frames.Length]);
    }

    /// <summary>Acerta tudo pelo estado: a casa, a vida e a intenção.</summary>
    public void Sync(Fighter f)
    {
        Position = CombatField.At(f.Pos);
        ZIndex = 1 + f.Pos.Y;
        _max = f.Stats.MaxHp;
        SetHp(f.Hp);
        _intent.Visible = _enemy && f.Up;
        if (!_intent.Visible)
            return;
        _intent.Text = f.Marked.IsEmpty ? Short(f.Intent) : "bote!";   // o bote armado cai antes do resto
        _intent.Size = new Vector2(_intent.GetThemeFont("font").GetStringSize(_intent.Text, fontSize: 8).X + 6, 12);
        float x = Mathf.Clamp((Cell - _intent.Size.X) / 2, -Position.X, CombatField.FieldSize.X - Position.X - _intent.Size.X);
        _intent.Position = new Vector2(x, Mathf.Max(FeetTop() - 14, -Position.Y - 6)).Floor();
    }

    /// <summary>A intenção numa palavra, que cabe na casa; a frase inteira vai no registro e ao passar o mouse.</summary>
    private static string Short(Intent i) => i switch
    {
        Intent.Strike => "ataque",
        Intent.Surround => "cerco",
        Intent.Shoot => "tiro",
        Intent.Pounce => "prepara",
        Intent.Curl => "enrola",
        _ => "chega"
    };

    /// <summary>Anda até a casa.</summary>
    public Tween Walk(GridPos to, float seconds)
    {
        _intent.Visible = false;
        ZIndex = 1 + to.Y;
        var t = CreateTween();
        t.TweenProperty(this, "position", CombatField.At(to), seconds);
        return t;
    }

    /// <summary>O golpe: avança meia casa na direção do alvo e volta.</summary>
    public void Lunge(Vector2 toward)
    {
        var home = Position;
        var t = CreateTween();
        t.TweenProperty(this, "position", home + (toward - home).Normalized() * 14, 0.08);
        t.TweenProperty(this, "position", home, 0.14);
    }

    public void Hit(int damage)
    {
        SetHp(Mathf.Max(0, _hp - damage));
        _intent.Visible = false;   // o número sobe no lugar dela; volta quando a ação termina
        var flash = _art.CreateTween();
        flash.TweenProperty(_art, "modulate", ErasTheme.Warn, 0.08);
        flash.TweenProperty(_art, "modulate", Colors.White, 0.25);
        Rise("-" + damage, ErasTheme.Text);
    }

    public int Hp => _hp;

    public void Miss()
    {
        _intent.Visible = false;
        Rise("errou", ErasTheme.Text);
    }

    public void Fall()
    {
        _intent.Visible = _bar.Visible = false;
        CreateTween().TweenProperty(this, "modulate:a", 0.0, 0.5);
    }

    private void SetHp(int hp)
    {
        _hp = hp;
        _life.Size = new Vector2(Mathf.Round((BarWidth - 2) * hp / (float)Mathf.Max(1, _max)), BarHeight - 2);
        _hpText.Text = $"{hp}/{_max}";
        _hpText.Size = new Vector2(BarWidth, 12);
    }

    private void Rise(string text, Color color)
    {
        var n = CombatField.Text(14, color, 60);
        n.Text = text;
        n.ZIndex = 30;
        n.Position = new Vector2(Cell / 2f - 30, FeetTop() - 18);
        AddChild(n);
        var t = n.CreateTween();
        t.TweenProperty(n, "position:y", n.Position.Y - 16, 0.8);
        t.TweenCallback(Callable.From(n.QueueFree));
    }

    /// <summary>Onde começa o desenho, sem o vazio de cima do quadro.</summary>
    private float FeetTop() => _art.Texture?.GetImage() is { } img ? _art.Position.Y + img.GetUsedRect().Position.Y : 0;
}

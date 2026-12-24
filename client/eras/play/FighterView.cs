#nullable enable
using System.Threading.Tasks;
using Eras.Core.Combat;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// Um lutador no campo: a arte com a sombra, a vida embaixo e, no inimigo, a intenção em cima. A origem é o canto da casa
/// (40×40); o pé fica a 4 px da base dela. As poses são as tags da folha (ready, walk, attack, strike, hurt, guard...); a
/// que a folha não tiver cai na de parado. Só mostra.
/// </summary>
public partial class FighterView : Control
{
    private const int Cell = CombatField.Cell, BarWidth = 36, BarHeight = 8;
    private const float CellSeconds = 0.36f;   // o tempo de andar uma casa
    private static readonly Vector2 BarPlace = new((Cell - BarWidth) / 2f, Cell - 3);
    private static readonly Vector2 Foot = new(32, 56);   // o pé no quadro 64×64

    private readonly UiKit _kit;
    private readonly string _sprite;
    private readonly Outfit _worn;
    private readonly bool _enemy;
    private TextureRect _art = null!;
    private Sprite2D _shadow = null!;
    private ColorRect _life = null!;
    private Label _hpText = null!, _intent = null!;
    private Control _bar = null!;
    private int _hp, _max;
    private double _clock;
    private Clip? _clip;
    private bool _loop = true, _left, _braced, _down, _walking;
    private float _pace = 1;
    private Vector2 _home;

    public FighterView(UiKit kit, string sprite, bool enemy, Outfit? worn = null)
    {
        _kit = kit;
        _sprite = sprite;
        _enemy = _left = enemy;
        _worn = worn ?? Outfit.None;
    }

    public override void _Ready()
    {
        Size = new Vector2(Cell, Cell);
        MouseFilter = MouseFilterEnum.Ignore;
        var feet = new Vector2(Cell / 2f, Cell - 4);
        var tex = _kit.Dressed(_sprite, _worn, 0);
        _shadow = CombatField.Cast(tex, feet, Foot, _enemy);
        AddChild(_shadow);
        _art = new TextureRect { Texture = tex, FlipH = _enemy, Position = feet - Foot, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_art);
        _bar = new Control { Position = BarPlace, Size = new Vector2(BarWidth, BarHeight), MouseFilter = MouseFilterEnum.Ignore };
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
        Rest();
    }

    public override void _Process(double delta)
    {
        _clock += delta * _pace;
        if (!_walking)
            _bar.Position = BarPlace + _home - Position;   // a barra fica na casa: não cobre a do outro no avanço
        _shadow.Texture = _art.Texture = _kit.Dressed(_sprite, _worn, _clip?.At(_clock, _loop) ?? 0);
    }

    private void Pose(string tag, bool loop, float pace = 1)
    {
        _clip = _kit.Clip(_sprite, tag + "_side") ?? _kit.Clip(_sprite, "ready_side") ?? _kit.Clip(_sprite, "idle_side");
        (_clock, _loop, _pace) = (0, loop, pace);
        _Process(0);
    }

    /// <summary>A pose de quem espera: caído, na defesa ou pronto.</summary>
    private void Rest() => Pose(_down ? "kneel" : _braced ? _enemy ? "curl" : "guard" : "ready", true);

    private async Task After(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    /// <summary>Vira para a casa. Na mesma coluna, fica como está.</summary>
    public void Face(GridPos to)
    {
        float dx = CombatField.At(to).X - Position.X;
        if (Mathf.Abs(dx) < 1)
            return;
        _left = dx < 0;
        _art.FlipH = _shadow.FlipH = _left;
        // a arte vira em volta do pé (x = 32 de 64): o quadro é simétrico nele, e a posição não muda
    }

    /// <summary>Acerta tudo pelo estado: a casa, a vida e a intenção.</summary>
    public void Sync(Fighter f)
    {
        Position = _home = CombatField.At(f.Pos);
        _braced = f.Defending;
        _down = !f.Up;
        Rest();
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

    /// <summary>Esconde a intenção enquanto o golpe acontece; o fim da ação a traz de volta.</summary>
    public void Hush() => _intent.Visible = false;

    /// <summary>Firma a defesa (ou se enrosca) já, sem esperar o fim do turno.</summary>
    public void Brace()
    {
        _braced = true;
        Rest();
    }

    /// <summary>
    /// Anda pelo caminho, casa por casa, com dois passos em cada uma: o pé não desliza. Empurrado, vai de uma vez e sem dar
    /// as costas.
    /// </summary>
    public Tween Walk(GridPos[] path, bool pushed)
    {
        _intent.Visible = false;
        Pose(pushed ? "hurt" : _kit.Clip(_sprite, "advance_side") != null ? "advance" : "walk", true);
        float each = pushed ? 0.2f : CellSeconds;
        if (!pushed)
            _pace = _clip!.Length / each;
        _walking = true;
        _bar.Position = BarPlace;
        var t = CreateTween();
        foreach (var cell in path)
        {
            t.TweenCallback(Callable.From(() =>
            {
                ZIndex = 1 + Mathf.Max(At.Y, cell.Y);
                if (!pushed)
                    Face(cell);
                if (!pushed && !_enemy)
                    Sound.Play("passo_a", 0.08f);
            }));
            t.TweenProperty(this, "position", CombatField.At(cell), each);
            if (!pushed && !_enemy)
                t.Parallel().TweenCallback(Callable.From(() => Sound.Play("passo_b", 0.08f))).SetDelay(each / 2);
            t.TweenCallback(Callable.From(() =>
            {
                _home = CombatField.At(cell);
                ZIndex = 1 + cell.Y;
            }));
        }
        t.TweenCallback(Callable.From(() => _walking = false));
        t.TweenCallback(Callable.From(Rest));
        return t;
    }

    /// <summary>
    /// O golpe até encostar: arma, avança e para no quadro do impacto. <paramref name="second"/>: o segundo golpe do turno
    /// sai de baixo para cima, de onde o primeiro parou. <paramref name="heavy"/>: arma por mais tempo.
    /// </summary>
    public async Task Attack(GridPos at, bool second, bool heavy)
    {
        _intent.Visible = false;
        ZIndex = 25;                               // a lâmina e o rastro passam na frente de quem apanha
        Face(at);
        string n = second && _kit.Clip(_sprite, "attack2_side") != null ? "2" : "";
        float pace = heavy ? 0.55f : 1;
        Pose("attack" + n, false, pace);
        float length = _clip!.Length / pace;
        if (!_enemy)
            CreateTween().TweenCallback(Callable.From(() => Sound.Play(heavy ? "corte_forte" : "corte", 0.08f))).SetDelay(Mathf.Max(0, length - 0.09f));
        var way = (CombatField.At(at) - _home).Normalized();
        var t = CreateTween();
        t.TweenProperty(this, "position", (_home - way * (heavy ? 5 : 3)).Round(), length * 0.7);
        t.TweenProperty(this, "position", (_home + way * (_enemy ? 8 : 9)).Round(), length * 0.3).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        await After(length);
        Pose("strike" + n, false);
        _pace = 0;                                 // para no impacto: é o que dá peso ao golpe
        await After(heavy ? 0.13 : 0.06);
        _pace = 1;
        var back = CreateTween();
        back.TweenInterval(_clip!.Length);
        back.TweenProperty(this, "position", _home, 0.16).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        back.Parallel().TweenCallback(Callable.From(Rest));
        back.TweenCallback(Callable.From(() => ZIndex = 1 + At.Y));
    }

    /// <summary>Apanha: clareia, dobra o corpo e recua na direção do golpe.</summary>
    public void Hit(int damage, Vector2 from, bool heavy)
    {
        SetHp(Mathf.Max(0, _hp - damage));
        _intent.Visible = false;   // o número sobe no lugar dela; volta quando a ação termina
        Pose("hurt", false);
        var flash = _art.CreateTween();
        flash.TweenProperty(_art, "modulate", new Color(6, 6, 6), 0.02);
        flash.TweenInterval(0.06);
        flash.TweenProperty(_art, "modulate", Colors.White, 0.12);
        Recoil(from, heavy ? 10 : 6, 0.3);
        Rise("-" + damage, heavy ? ErasTheme.Gold : ErasTheme.Text, heavy ? 18 : 14);
    }

    /// <summary>Sai para trás e volta, na direção contrária à de quem ataca.</summary>
    private void Recoil(Vector2 from, float distance, double stay)
    {
        var t = CreateTween();
        t.TweenProperty(this, "position", (_home + (_home - from).Normalized() * distance).Round(), 0.06);
        t.TweenInterval(stay);
        t.TweenProperty(this, "position", _home, 0.14);
        t.TweenCallback(Callable.From(Rest));
    }

    public int Hp => _hp;

    /// <summary>O canto da casa onde está, sem o avanço do golpe.</summary>
    public Vector2 Home => _home;

    /// <summary>A casa onde está.</summary>
    public GridPos At => new((int)_home.X / Cell, (int)_home.Y / Cell);

    /// <summary>O golpe não pegou: esquiva para trás.</summary>
    public void Miss(Vector2 from)
    {
        _intent.Visible = false;
        Recoil(from, 7, 0.12);
        Rise("errou", ErasTheme.Text, 14);
    }

    public void Fall()
    {
        _intent.Visible = _bar.Visible = false;
        _down = true;
        if (_kit.Clip(_sprite, "kneel_side") != null)
        {
            Rest();
            return;
        }
        Pose("hurt", false);
        AddChild(new HitSpark(Vector2.Up, true) { Position = new Vector2(Cell / 2f, Cell / 2f) });
        CreateTween().TweenProperty(this, "modulate:a", 0.0, 0.6);
    }

    private void SetHp(int hp)
    {
        _hp = hp;
        _life.Size = new Vector2(Mathf.Round((BarWidth - 2) * hp / (float)Mathf.Max(1, _max)), BarHeight - 2);
        _hpText.Text = $"{hp}/{_max}";
        _hpText.Size = new Vector2(BarWidth, 12);
    }

    private void Rise(string text, Color color, int size)
    {
        var n = CombatField.Text(size, color, 60);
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

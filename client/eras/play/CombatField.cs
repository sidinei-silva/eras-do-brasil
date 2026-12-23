#nullable enable
using Eras.Core.Combat;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// O campo da janela da luta (560×220): o cenário montado com as peças do lugar, as quatro faixas (sua Atrás, sua
/// Frente, Frente inimiga, Atrás inimiga; só o tom do chão muda) e os dois lutadores, com vida embaixo e intenção em
/// cima. Só desenha: a regra é do core.
/// </summary>
public partial class CombatField : Control
{
    public static readonly Vector2 FieldSize = new(560, 220);

    private const float FeetY = 172, BandTop = 100;
    private const int BarWidth = 72;

    private readonly CombatStation _station;
    private readonly UiKit _kit;
    private TextureRect _player = null!, _enemy = null!;
    private ColorRect _playerLife = null!, _enemyLife = null!;
    private Label _playerText = null!, _enemyText = null!, _playerDefense = null!, _enemyDefense = null!, _intent = null!;
    private Control _playerBar = null!, _enemyBar = null!;
    private Control _result = null!;
    private int _playerHp = -1, _enemyHp = -1;
    private Row? _playerRow, _enemyRow;
    private double _clock;

    public CombatField(CombatStation station, UiKit kit)
    {
        _station = station;
        _kit = kit;
    }

    public override void _Ready()
    {
        Size = FieldSize;
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        var scene = new Control { Size = FieldSize, Modulate = new Color(_station.Light), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(scene);
        scene.AddChild(new ColorRect { Color = new Color(_station.Ground), Size = FieldSize, MouseFilter = MouseFilterEnum.Ignore });
        var back = new Control { Size = FieldSize, Modulate = new Color(0.78f, 0.76f, 0.8f), MouseFilter = MouseFilterEnum.Ignore };
        foreach (var piece in _station.Scene)
        {
            var foot = new Vector2(piece.X, piece.Y) * _station.Zoom;
            if (piece.Stands && _kit.Frame(piece.Asset) is { } tex)
                scene.AddChild(Cast(tex, foot, new Vector2(tex.GetWidth() / 2f, tex.GetHeight()), false, _station.Zoom));
            (piece.Stands ? back : scene).AddChild(Art(piece.Asset, 0, foot));
        }
        AddBands(scene);
        scene.AddChild(back);
        _player = Art(_station.PlayerSprite, _station.PlayerFrames[0], Vector2.Zero);
        _enemy = Art(_station.EnemySprite, _station.EnemyFrames[0], Vector2.Zero);
        _enemy.FlipH = true;
        AddChild(_player);
        AddChild(_enemy);
        foreach (var who in new[] { _player, _enemy })
            if (who.Texture is { } tex)
            {
                var shadow = Cast(tex, new Vector2(32, 56), new Vector2(32, 56), who.FlipH, 1);
                shadow.ShowBehindParent = true;
                who.AddChild(shadow);
            }
        (_playerBar, _playerLife, _playerText, _playerDefense) = LifeBar();
        (_enemyBar, _enemyLife, _enemyText, _enemyDefense) = LifeBar();
        _intent = Text(9, ErasTheme.Gold, 108);
        _intent.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = new Color(ErasTheme.Ink, 0.85f), BorderColor = ErasTheme.Warn, BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1 });
        AddChild(_intent);
        _result = new Control { Position = new Vector2(320, 70), Size = new Vector2(200, 70), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_result);
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        int beat = (int)(_clock / 0.5);
        _player.Texture = _kit.Frame(_station.PlayerSprite, _station.PlayerFrames[beat % _station.PlayerFrames.Length]);
        _enemy.Texture = _kit.Frame(_station.EnemySprite, _station.EnemyFrames[beat % _station.EnemyFrames.Length]);
    }

    public void Show(CombatState s)
    {
        bool on = s.Outcome == CombatOutcome.Ongoing;
        Place(_player, _playerBar, s.Player.Row == Row.Front ? 184 : 64, _playerRow != null && _playerRow != s.Player.Row);
        float ex = s.Enemy.Row == Row.Front ? 376 : 496;
        Place(_enemy, _enemyBar, ex, _enemyRow != null && _enemyRow != s.Enemy.Row);
        SetLife(_playerLife, _playerText, _playerDefense, s.Player, s.Rules.DefendBonus);
        SetLife(_enemyLife, _enemyText, _enemyDefense, s.Enemy, s.Rules.DefendBonus);
        if (_playerHp > s.Player.Hp)
            Hit(_player, _playerHp - s.Player.Hp);
        if (_enemyHp > s.Enemy.Hp)
            Hit(_enemy, _enemyHp - s.Enemy.Hp);
        _intent.Text = "! " + CombatRules.IntentText(s.EnemyIntent);
        _intent.Visible = on;
        _intent.Size = new Vector2(108, 14);   // o Label nasce com a altura da fonte padrão e não encolhe sozinho
        _intent.Position = new Vector2(Mathf.Min(ex - 54, FieldSize.X - 112), FeetY - Tall(_enemy) - 20);
        if (!on)
            (s.Outcome == CombatOutcome.Cleansed ? _enemy : _player).CreateTween().TweenProperty(s.Outcome == CombatOutcome.Cleansed ? _enemy : _player, "modulate:a", 0.0, 0.6);
        _playerBar.Visible = s.Outcome != CombatOutcome.Fallen;
        _enemyBar.Visible = s.Outcome != CombatOutcome.Cleansed;
        (_playerHp, _enemyHp, _playerRow, _enemyRow) = (s.Player.Hp, s.Enemy.Hp, s.Player.Row, s.Enemy.Row);
    }

    /// <summary>O resultado da luta, no lugar do inimigo.</summary>
    public void ShowResult(Control panel, params (string text, Color color)[] lines)
    {
        panel.Size = _result.Size;
        _result.AddChild(panel);
        for (int i = 0; i < lines.Length; i++)
        {
            var l = Text(i == 0 ? 11 : 9, lines[i].color, _result.Size.X);
            l.Text = lines[i].text;
            l.Position = new Vector2(0, 10 + i * 17);
            _result.AddChild(l);
        }
        _result.Visible = true;
    }

    private void Place(TextureRect t, Control bar, float x, bool walk)
    {
        var to = new Vector2(x, FeetY) - Foot(t);
        var barTo = new Vector2(x - BarWidth / 2f, FeetY + 8);
        if (!walk)
        {
            t.Position = to;
            bar.Position = barTo;
            return;
        }
        t.CreateTween().TweenProperty(t, "position", to, 0.3);
        bar.CreateTween().TweenProperty(bar, "position", barTo, 0.3);
    }

    /// <summary>O pé da peça na tela: os personagens têm quadro 64×64 com o pé em (32,56); o resto, embaixo no meio.</summary>
    private Vector2 Foot(TextureRect t)
    {
        var size = t.Texture?.GetSize() ?? Vector2.Zero;
        bool actor = t == _player || t == _enemy;
        return new Vector2(size.X / 2, actor ? 56 : size.Y) * _station.Zoom;
    }

    /// <summary>A altura desenhada do personagem na tela (sem o vazio do quadro).</summary>
    private float Tall(TextureRect t) =>
        t.Texture?.GetImage() is { } img ? (56 - img.GetUsedRect().Position.Y) * _station.Zoom : 0;

    /// <summary>
    /// A sombra projetada, para cima e à direita e atrás da peça, como no mapa: a silhueta deitada a partir do pé.
    /// </summary>
    private static Sprite2D Cast(Texture2D tex, Vector2 at, Vector2 foot, bool flip, float zoom)
    {
        var s = new Sprite2D
        {
            Texture = tex, Centered = false, Offset = -foot, FlipH = flip, Material = Silhouette, TextureFilter = TextureFilterEnum.Nearest,
            Transform = new Transform2D(new Vector2(zoom, 0), new Vector2(-0.8f, 0.35f) * zoom, at)
        };
        return s;
    }

    private static readonly ShaderMaterial Silhouette = BuildSilhouette();

    private static ShaderMaterial BuildSilhouette()
    {
        var m = new ShaderMaterial { Shader = new Shader { Code = "shader_type canvas_item; uniform vec4 tint : source_color; void fragment() { COLOR = vec4(tint.rgb, step(0.5, texture(TEXTURE, UV).a) * tint.a); }" } };
        m.SetShaderParameter("tint", new Color(ErasTheme.Shadow, 0.4f));
        return m;
    }

    /// <summary>As quatro faixas de posição no chão, em tons próximos e com a borda irregular em pixels da arte.</summary>
    private void AddBands(Control scene)
    {
        var bands = new (float from, float to, Color tone)[]
        {
            (0, 124, new Color(ErasTheme.Shadow, 0.16f)), (124, 280, new Color(ErasTheme.Text, 0.08f)),
            (280, 436, new Color(ErasTheme.Warn, 0.12f)), (436, FieldSize.X, new Color(ErasTheme.Shadow, 0.16f))
        };
        int z = _station.Zoom;
        for (float y = BandTop; y < FieldSize.Y; y += z * 2)
        {
            float Edge(float x) => x <= 0 || x >= FieldSize.X ? x : x + z * Mathf.Round(3 * Mathf.Sin(y * 0.11f + x) + 2 * Mathf.Sin(y * 0.37f + x * 2));
            foreach (var (from, to, tone) in bands)
                scene.AddChild(new ColorRect { Color = tone with { A = tone.A * Mathf.Min(1, (y - BandTop + z * 2) / 48) }, Position = new Vector2(Edge(from), y), Size = new Vector2(Edge(to) - Edge(from), z * 2), MouseFilter = MouseFilterEnum.Ignore });
        }
    }

    private void Hit(TextureRect who, int damage)
    {
        var flash = who.CreateTween();
        flash.TweenProperty(who, "modulate", ErasTheme.Warn, 0.08);
        flash.TweenProperty(who, "modulate", Colors.White, 0.25);
        var n = Text(14, ErasTheme.Text, 60);
        n.Text = "-" + damage;
        n.Position = who.Position + Foot(who) + new Vector2(-30, -Tall(who) - 6);
        AddChild(n);
        var rise = n.CreateTween();
        rise.TweenProperty(n, "position:y", n.Position.Y - 18, 0.8);
        rise.TweenCallback(Callable.From(n.QueueFree));
    }

    private (Control bar, ColorRect life, Label text, Label defense) LifeBar()
    {
        var bar = new Control { Size = new Vector2(BarWidth, 12), MouseFilter = MouseFilterEnum.Ignore };
        bar.AddChild(new ColorRect { Color = ErasTheme.Ink, Size = new Vector2(BarWidth, 12), MouseFilter = MouseFilterEnum.Ignore });
        var life = new ColorRect { Color = ErasTheme.Life, Position = Vector2.One, Size = new Vector2(BarWidth - 2, 10), MouseFilter = MouseFilterEnum.Ignore };
        bar.AddChild(life);
        var text = Text(9, ErasTheme.Text, BarWidth);
        text.Position = new Vector2(0, -1);
        bar.AddChild(text);
        var defense = Text(9, ErasTheme.Text, BarWidth);
        defense.Position = new Vector2(0, 12);
        bar.AddChild(defense);
        AddChild(bar);
        return (bar, life, text, defense);
    }

    private static void SetLife(ColorRect life, Label text, Label defense, Fighter f, int bonus)
    {
        life.Size = new Vector2(Mathf.Round((BarWidth - 2) * f.Hp / (float)f.Stats.MaxHp), 10);
        text.Text = $"{f.Hp}/{f.Stats.MaxHp}";
        defense.Text = $"Defesa {f.Stats.Defense + (f.Defending ? bonus : 0)}";
        defense.AddThemeColorOverride("font_color", f.Defending ? ErasTheme.Gold : ErasTheme.Text);
    }

    private TextureRect Art(string asset, int frame, Vector2 foot)
    {
        var tex = _kit.Frame(asset, frame);
        var size = tex?.GetSize() ?? Vector2.Zero;
        return new TextureRect
        {
            Texture = tex, Scale = Vector2.One * _station.Zoom, MouseFilter = MouseFilterEnum.Ignore,
            Position = foot - new Vector2(size.X / 2, size.Y) * _station.Zoom
        };
    }

    private static Label Text(int size, Color color, float width)
    {
        var l = new Label { Size = new Vector2(width, 12), HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", ErasTheme.Ink);
        l.AddThemeConstantOverride("outline_size", 3);
        return l;
    }
}

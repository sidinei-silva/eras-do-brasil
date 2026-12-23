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
    private Label _playerText = null!, _enemyText = null!, _intent = null!;
    private Control _playerBar = null!, _enemyBar = null!;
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
        foreach (var piece in _station.Scene)
            scene.AddChild(Art(piece.Asset, 0, new Vector2(piece.X, piece.Y) * _station.Zoom));
        if (_station.AllowShift)   // sem troca de posição, as faixas não dizem nada
            foreach (var x in new[] { 124f, 316f })   // as duas Frentes, um tom acima do chão
                AddChild(new ColorRect { Color = new Color(ErasTheme.Text, 0.07f), Position = new Vector2(x, BandTop), Size = new Vector2(120, FieldSize.Y - BandTop), MouseFilter = MouseFilterEnum.Ignore });
        _player = Art(_station.PlayerSprite, _station.PlayerFrames[0], Vector2.Zero);
        _enemy = Art(_station.EnemySprite, _station.EnemyFrames[0], Vector2.Zero);
        _enemy.FlipH = true;
        AddShadow(_player);
        AddShadow(_enemy);
        AddChild(_player);
        AddChild(_enemy);
        (_playerBar, _playerLife, _playerText) = LifeBar();
        (_enemyBar, _enemyLife, _enemyText) = LifeBar();
        _intent = Text(9, ErasTheme.Gold, 140);
        AddChild(_intent);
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
        SetLife(_playerLife, _playerText, s.Player);
        SetLife(_enemyLife, _enemyText, s.Enemy);
        if (_playerHp > s.Player.Hp)
            Hit(_player, _playerHp - s.Player.Hp);
        if (_enemyHp > s.Enemy.Hp)
            Hit(_enemy, _enemyHp - s.Enemy.Hp);
        _intent.Text = on ? CombatRules.IntentText(s.EnemyIntent) : "";
        _intent.Position = new Vector2(ex - 70, FeetY - Tall(_enemy) - 18);
        if (!on)
            (s.Outcome == CombatOutcome.Cleansed ? _enemy : _player).CreateTween().TweenProperty(s.Outcome == CombatOutcome.Cleansed ? _enemy : _player, "modulate:a", 0.0, 0.6);
        (_playerHp, _enemyHp, _playerRow, _enemyRow) = (s.Player.Hp, s.Enemy.Hp, s.Player.Row, s.Enemy.Row);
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

    /// <summary>A sombra no chão, em degraus de pixel da arte; anda com o personagem.</summary>
    private void AddShadow(TextureRect who)
    {
        var img = who.Texture?.GetImage();
        if (img == null)
            return;
        var used = img.GetUsedRect();
        float cx = used.Position.X + used.Size.X / 2f, half = used.Size.X * 0.5f;
        for (int i = 0; i < 3; i++)
        {
            float w = Mathf.Round(half * (i == 1 ? 1f : 0.8f));
            who.AddChild(new ColorRect
            {
                Color = new Color(ErasTheme.Shadow, 0.45f), Position = new Vector2(Mathf.Round(cx - w), 54 + i), Size = new Vector2(w * 2, 1),
                ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore
            });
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

    private (Control bar, ColorRect life, Label text) LifeBar()
    {
        var bar = new Control { Size = new Vector2(BarWidth, 12), MouseFilter = MouseFilterEnum.Ignore };
        bar.AddChild(new ColorRect { Color = ErasTheme.Ink, Size = new Vector2(BarWidth, 12), MouseFilter = MouseFilterEnum.Ignore });
        var life = new ColorRect { Color = ErasTheme.Life, Position = Vector2.One, Size = new Vector2(BarWidth - 2, 10), MouseFilter = MouseFilterEnum.Ignore };
        bar.AddChild(life);
        var text = Text(9, ErasTheme.Text, BarWidth);
        text.Position = new Vector2(0, -1);
        bar.AddChild(text);
        AddChild(bar);
        return (bar, life, text);
    }

    private static void SetLife(ColorRect life, Label text, Fighter f)
    {
        life.Size = new Vector2(Mathf.Round((BarWidth - 2) * f.Hp / (float)f.Stats.MaxHp), 10);
        text.Text = $"{f.Hp}/{f.Stats.MaxHp}{(f.Defending ? " Def" : "")}";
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

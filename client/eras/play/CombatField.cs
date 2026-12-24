#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Eras.Core.Combat;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// O campo da luta (11×6 casas de 40 px, 440×240): o chão do lugar, as casas, os obstáculos e os lutadores. Acende onde dá
/// para andar, quem dá para golpear e as casas do bote. Avisa a casa clicada e a casa sob o mouse; a regra é do core.
/// </summary>
public partial class CombatField : Control
{
    public const int Cell = 40;
    private const int Bleed = 4;   // o cenário passa um pouco da grade, em volta

    public static Vector2 FieldSize { get; private set; }

    private readonly CombatStation _station;
    private readonly UiKit _kit;
    private readonly Outfit _worn;
    private readonly List<FighterView> _views = [];
    private Control _marks = null!;
    private CombatState? _s;
    private bool _open;
    private readonly HashSet<int> _landed = [];   // de quem o bote já caiu nesta passagem
    private GridPos? _hover;

    public event Action<GridPos>? Clicked;
    public event Action<GridPos?>? Hovered;

    public CombatField(CombatStation station, UiKit kit, Field field, Outfit worn)
    {
        _station = station;
        _kit = kit;
        _worn = worn;
        FieldSize = new Vector2(field.Width, field.Height) * Cell;
    }

    public static Vector2 At(GridPos p) => new(p.X * Cell, p.Y * Cell);

    public FighterView this[int fighter] => _views[fighter];

    public override void _Ready()
    {
        Size = FieldSize;
        MouseFilter = MouseFilterEnum.Stop;
        var clip = new Control { Position = new Vector2(-Bleed, -Bleed), Size = FieldSize + Vector2.One * Bleed * 2, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(clip);
        var scene = new Control { Size = clip.Size, Modulate = new Color(_station.Light), MouseFilter = MouseFilterEnum.Ignore };
        clip.AddChild(scene);
        scene.AddChild(new ColorRect { Color = new Color(_station.Ground), Size = clip.Size, MouseFilter = MouseFilterEnum.Ignore });
        foreach (var piece in _station.Scene)
            Put(scene, piece.Asset, new Vector2(piece.X + Bleed, piece.Y + Bleed), piece.Stands);
        _marks = new Control { Size = FieldSize, MouseFilter = MouseFilterEnum.Ignore };
        _marks.Draw += DrawMarks;
        AddChild(_marks);
        foreach (var o in _station.Obstacles)
        {
            var holder = new Control { ZIndex = 1 + o.Y, Modulate = new Color(_station.Light), MouseFilter = MouseFilterEnum.Ignore };
            AddChild(holder);
            Put(holder, o.Asset, At(new GridPos(o.X, o.Y)) + new Vector2(Cell * o.Width / 2f, Cell - 4), true);
        }
        Add(new FighterView(_kit, _station.PlayerSprite, false, _worn));
        foreach (var e in _station.Enemies)
            Add(new FighterView(_kit, e.Sprite, true));
        MouseExited += () => SetHover(null);
    }

    /// <summary>Acerta o campo pelo estado. <paramref name="open"/>: é a vez do jogador, e as casas acendem.</summary>
    public void Sync(CombatState s, bool open)
    {
        _s = s;
        _landed.Clear();
        _open = open && s.Outcome == CombatOutcome.Ongoing;
        _views[0].Sync(s.Player);
        for (int i = 0; i < s.Enemies.Length; i++)
            _views[i + 1].Sync(s.Enemies[i]);
        for (int i = 0; i < s.Enemies.Length; i++)
            if (s.Enemies[i].Up)
                _views[i + 1].Face(s.Player.Pos);
        if (s.Enemies.Where(e => e.Up).OrderBy(e => e.Pos.DistanceTo(s.Player.Pos)).FirstOrDefault() is { } near)
            _views[0].Face(near.Pos);
        _marks.QueueRedraw();
        Hovered?.Invoke(_hover);
    }

    /// <summary>O impacto: a faísca no alvo, na direção do golpe, e o campo treme.</summary>
    public void Impact(int fighter, Vector2 from, bool heavy)
    {
        var v = _views[fighter];
        AddChild(new HitSpark((v.Position - from).Normalized(), heavy) { Position = v.Position + new Vector2(Cell / 2f, Cell / 2f - 4), ZIndex = 40 });
        var home = Position;
        var shake = CreateTween();
        float force = heavy ? 4 : 2;
        for (int i = 0; i < 4; i++, force *= 0.6f)
            shake.TweenProperty(this, "position", (home + new Vector2(i % 2 == 0 ? force : -force, i < 2 ? 1 : 0)).Round(), 0.035);
        shake.TweenProperty(this, "position", home, 0.03);
    }

    /// <summary>Apaga as casas enquanto as ações são mostradas; as do bote continuam.</summary>
    public void Close()
    {
        _open = false;
        _marks.QueueRedraw();
    }

    /// <summary>O bote deste lutador caiu: apaga as casas dele.</summary>
    public void Land(int fighter)
    {
        if (_landed.Add(fighter))
            _marks.QueueRedraw();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m)
            SetHover(CellAt(m.Position));
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b && CellAt(b.Position) is { } c)
        {
            SetHover(c);
            Clicked?.Invoke(c);
        }
    }

    private void SetHover(GridPos? c)
    {
        if (c == _hover)
            return;
        _hover = c;
        _marks.QueueRedraw();
        Hovered?.Invoke(c);
    }

    private GridPos? CellAt(Vector2 p) =>
        new Rect2(Vector2.Zero, FieldSize).HasPoint(p) ? new GridPos((int)p.X / Cell, (int)p.Y / Cell) : null;

    private void DrawMarks()
    {
        var line = new Color(ErasTheme.Shadow, 0.28f);
        for (float x = 0; x <= FieldSize.X; x += Cell)
            _marks.DrawRect(new Rect2(x, 0, 1, FieldSize.Y), line);
        for (float y = 0; y <= FieldSize.Y; y += Cell)
            _marks.DrawRect(new Rect2(0, y, FieldSize.X, 1), line);
        if (_s is not { } s)
            return;
        if (_open)
        {
            var start = CombatRules.StartCells(s).ToHashSet();
            foreach (var c in start)
                Fill(c, ErasTheme.Gold, 0.22f, 0.7f);
            if (s.ActionsLeft > 0)
                foreach (var c in CombatRules.Reachable(s).Keys.Where(c => !start.Contains(c)))
                    Fill(c, ErasTheme.Text, 0.16f, 0.4f);
            if (s.ActionsLeft > 0 && s.AttacksThisTurn < s.Rules.MaxAttacksPerTurn)
                foreach (var e in s.Enemies.Where(e => e.Up && e.Pos.DistanceTo(s.Player.Pos) <= s.Player.Stats.Range))
                    Fill(e.Pos, ErasTheme.Good, 0.3f, 1);
        }
        foreach (var c in s.Enemies.Where((e, i) => e.Up && !_landed.Contains(i + 1)).SelectMany(e => e.Marked))
        {
            Fill(c, ErasTheme.Life, 0.34f, 1);
            for (int k = 6; k < Cell - 4; k += 9)   // riscas: a casa marcada não depende só da cor
                _marks.DrawLine(At(c) + new Vector2(k, 4), At(c) + new Vector2(4, k), new Color(ErasTheme.Life, 0.8f), 1);
        }
        if (_open && _hover is { } h)
            Fill(h, ErasTheme.Gold, 0, 1);
    }

    private void Fill(GridPos c, Color color, float fill, float border)
    {
        var r = new Rect2(At(c) + new Vector2(2, 2), new Vector2(Cell - 3, Cell - 3));
        if (fill > 0)
            _marks.DrawRect(r, new Color(color, fill));
        _marks.DrawRect(r.Grow(-0.5f), new Color(color, border), false, 1);
    }

    private void Add(FighterView v)
    {
        _views.Add(v);
        AddChild(v);
    }

    private void Put(Control parent, string asset, Vector2 foot, bool stands)
    {
        if (_kit.Frame(asset) is not { } tex)
            return;
        var pivot = new Vector2(Mathf.Floor(tex.GetWidth() / 2f), tex.GetHeight());
        if (stands)
            parent.AddChild(Cast(tex, foot, pivot, false));
        parent.AddChild(new TextureRect { Texture = tex, Position = foot - pivot, MouseFilter = MouseFilterEnum.Ignore });
    }

    /// <summary>A sombra projetada, para cima e à direita, como no mapa: a silhueta deitada a partir do pé.</summary>
    public static Sprite2D Cast(Texture2D? tex, Vector2 at, Vector2 foot, bool flip) => new()
    {
        Texture = tex, Centered = false, Offset = -foot, FlipH = flip, Material = Silhouette, TextureFilter = TextureFilterEnum.Nearest,
        Transform = new Transform2D(new Vector2(1, 0), new Vector2(-0.8f, 0.35f), at)
    };

    private static readonly ShaderMaterial Silhouette = BuildSilhouette();

    private static ShaderMaterial BuildSilhouette()
    {
        var m = new ShaderMaterial { Shader = new Shader { Code = "shader_type canvas_item; uniform vec4 tint : source_color; void fragment() { COLOR = vec4(tint.rgb, step(0.5, texture(TEXTURE, UV).a) * tint.a); }" } };
        m.SetShaderParameter("tint", new Color(ErasTheme.Shadow, 0.4f));
        return m;
    }

    public static Label Text(int size, Color color, float width)
    {
        var l = new Label { Size = new Vector2(width, 12), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", ErasTheme.Ink);
        l.AddThemeConstantOverride("outline_size", 3);
        return l;
    }
}

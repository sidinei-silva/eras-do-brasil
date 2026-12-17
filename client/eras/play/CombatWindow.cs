#nullable enable
using System;
using System.Collections.Generic;
using Eras.Client.Hud;
using Eras.Core.Combat;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// O combate em grade (D5: modal por cima do mapa escurecido). Mostra a grade no chão com o tocado e o inimigo, a
/// faixa da vez (rodada, ações que restam, a intenção do inimigo) e as ações: Andar (escolha a casa), Golpear,
/// Defender e Encerrar turno; teclas 1 a 4. Tudo passa pelo core (CombatRules). Na vitória marca a variável da luta;
/// na queda a vida volta cheia e a luta pode ser tentada de novo.
/// </summary>
public partial class CombatWindow : Control
{
    private const int Cell = 32;

    private readonly Node _jogo;
    private readonly PlayState _play;
    private readonly CombatStation _station;
    private readonly UiKit _kit;
    private readonly HudConfig _hud;
    private readonly Action<string> _outerLog;
    private CombatState _s;
    private Vector2 _origin;
    private bool _moving;
    private readonly List<ColorRect> _cells = new();
    private TextureRect _player = null!, _enemy = null!, _cursor = null!;
    private Label _turn = null!, _intent = null!, _hpPlayer = null!, _hpEnemy = null!;
    private GameLog _log = null!;
    private Button _move = null!, _attack = null!, _defend = null!, _end = null!, _done = null!;

    public CombatWindow(Node jogo, PlayState play, CombatStation station, UiKit kit, HudConfig hud, Action<string> log)
    {
        _jogo = jogo;
        _play = play;
        _station = station;
        _kit = kit;
        _hud = hud;
        _outerLog = log;
        var player = play.Loadout.ToFighter(play.Rules, "tocado", "Você");
        var enemy = play.Content.Enemy(station.Enemy);
        _s = CombatRules.Start(play.Rules, station.Width, station.Height, player, new GridPos(station.PlayerX, station.PlayerY),
            enemy, new GridPos(station.EnemyX, station.EnemyY), (ulong)Time.GetTicksUsec());
        int life = play.Life;
        if (life > 0 && life < player.MaxHp)
            _s = _s with { Player = _s.Player with { Hp = life } };
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = new Color(ErasTheme.Ink, 0.72f), MouseFilter = MouseFilterEnum.Stop });
        _origin = new Vector2((640 - _s.Width * Cell) / 2, 76);

        // a faixa da vez
        var strip = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        strip.Position = new Vector2(120, 8);
        strip.Size = new Vector2(400, 44);
        AddChild(strip);
        _turn = Small(new Vector2(10, 5), 380, ErasTheme.Gold);
        _hpPlayer = Small(new Vector2(10, 17), 180, ErasTheme.Text);
        _hpEnemy = Small(new Vector2(200, 17), 190, ErasTheme.Text);
        _intent = Small(new Vector2(10, 28), 380, ErasTheme.Warn);
        strip.AddChild(_turn);
        strip.AddChild(_hpPlayer);
        strip.AddChild(_hpEnemy);
        strip.AddChild(_intent);

        // a grade no chão
        for (int y = 0; y < _s.Height; y++)
            for (int x = 0; x < _s.Width; x++)
            {
                var c = new ColorRect { Position = CellPos(new GridPos(x, y)) + Vector2.One, Size = new Vector2(Cell - 2, Cell - 2), MouseFilter = MouseFilterEnum.Ignore };
                c.SetMeta("x", x);
                c.SetMeta("y", y);
                _cells.Add(c);
                AddChild(c);
            }
        _cursor = new TextureRect { Texture = _kit.Frame("asset:cursor_da_grade"), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        AddChild(_cursor);
        _player = Sprite(_station.PlayerSprite, _station.PlayerFrame, false);
        _enemy = Sprite(_station.EnemySprite, _station.EnemyFrame, true);

        // as ações
        var bar = new HBoxContainer { Position = new Vector2(120, 76 + _s.Height * Cell + 10), Size = new Vector2(400, 18) };
        bar.AddThemeConstantOverride("separation", 4);
        AddChild(bar);
        _move = Act(bar, "1 Andar", () => { _moving = !_moving; Refresh(); });
        _attack = Act(bar, "2 Golpear", () => Apply(CombatRules.Attack(_s)));
        _defend = Act(bar, "3 Defender", () => Apply(CombatRules.Defend(_s)));
        _end = Act(bar, "4 Encerrar", () => Apply(CombatRules.EndTurn(_s)));
        _done = Act(bar, "Continuar", Finish);
        _done.Visible = false;

        var logPanel = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        logPanel.Position = new Vector2(120, 76 + _s.Height * Cell + 32);
        logPanel.Size = new Vector2(400, 58);
        AddChild(logPanel);
        _log = new GameLog(4, 30, fromTop: true) { Position = new Vector2(8, 4), Size = new Vector2(384, 50) };
        logPanel.AddChild(_log);
        _log.Add($"{_s.Enemy.Stats.Name} na sua frente. {_s.Enemy.Stats.Name} {CombatRules.IntentText(_s.EnemyIntent)}.");
        Freeze(true);
        Refresh();
        (_attack.Disabled ? _move : _attack).CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _ExitTree() => Freeze(false);

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            Button? b = k.Keycode switch { Key.Key1 => _move, Key.Key2 => _attack, Key.Key3 => _defend, Key.Key4 => _end, _ => null };
            if (k.Keycode == Key.Escape && _moving)
            {
                _moving = false;
                Refresh();
                GetViewport().SetInputAsHandled();
            }
            else if (b is { Visible: true, Disabled: false })
            {
                b.EmitSignal(BaseButton.SignalName.Pressed);
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (!_moving)
            return;
        if (e is InputEventMouseMotion mm)
        {
            var g = ToGrid(mm.Position);
            _cursor.Visible = g is { } p && _s.InGrid(p);
            if (g is { } q)
                _cursor.Position = CellPos(q);
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb && ToGrid(mb.Position) is { } to && _s.InGrid(to))
        {
            GetViewport().SetInputAsHandled();
            _moving = false;
            Apply(CombatRules.Move(_s, to));
        }
    }

    /// <summary>Teste: joga a luta sozinho (chega perto, golpeia, encerra o turno) até acabar, e fecha.</summary>
    public async void AutoPlay()
    {
        while (_s.Outcome == CombatOutcome.Ongoing)
        {
            await ToSignal(GetTree().CreateTimer(0.05), SceneTreeTimer.SignalName.Timeout);
            if (_s.ActionsLeft > 0 && _s.Player.Pos.DistanceTo(_s.Enemy.Pos) > _s.Player.Stats.Range)
            {
                var p = _s.Player.Pos;
                int dx = Math.Sign(_s.Enemy.Pos.X - p.X), dy = Math.Sign(_s.Enemy.Pos.Y - p.Y);
                var to = p;
                for (int i = 0; i < _s.Player.Stats.Move && to.DistanceTo(_s.Enemy.Pos) > _s.Player.Stats.Range; i++)
                    to = dx != 0 && to.X + dx != _s.Enemy.Pos.X || dy == 0 ? new GridPos(to.X + dx, to.Y) : new GridPos(to.X, to.Y + dy);
                Apply(CombatRules.Move(_s, to));
            }
            else if (!_attack.Disabled)
                Apply(CombatRules.Attack(_s));
            else
                Apply(CombatRules.EndTurn(_s));
        }
        GD.Print($"ERAS luta {_s.Outcome} rodadas={_s.Round} vida={_s.Player.Hp}");
    }

    private void Apply(CombatStep step)
    {
        _s = step.State;
        foreach (var l in step.Log)
            _log.Add(l);
        Refresh();
    }

    private void Refresh()
    {
        bool on = _s.Outcome == CombatOutcome.Ongoing;
        _turn.Text = on ? $"Rodada {_s.Round} · sua vez · ações: {_s.ActionsLeft}/{_s.Rules.PlayerActions}"
            : _s.Outcome == CombatOutcome.Cleansed ? $"{_s.Enemy.Stats.Name} foi limpo." : "Você caiu.";
        _hpPlayer.Text = $"Você {_s.Player.Hp}/{_s.Player.Stats.MaxHp}{(_s.Player.Defending ? " · defendendo" : "")}";
        _hpEnemy.Text = $"{_s.Enemy.Stats.Name} {_s.Enemy.Hp}/{_s.Enemy.Stats.MaxHp}{(_s.Enemy.Defending ? " · enroscado" : "")}";
        _intent.Text = on ? $"Intenção: {_s.Enemy.Stats.Name} {CombatRules.IntentText(_s.EnemyIntent)}" : "";
        foreach (var c in _cells)
        {
            var p = new GridPos((int)c.GetMeta("x"), (int)c.GetMeta("y"));
            int d = _s.Player.Pos.DistanceTo(p);
            bool reach = _moving && d > 0 && d <= _s.Player.Stats.Move && p != _s.Enemy.Pos;
            bool inRange = _s.Enemy.Pos == p && _s.Player.Pos.DistanceTo(p) <= _s.Player.Stats.Range;
            c.Color = reach ? new Color(ErasTheme.Gold, 0.28f) : inRange ? new Color(ErasTheme.Warn, 0.3f) : new Color(ErasTheme.Text, 0.07f);
        }
        _player.Position = SpritePos(_s.Player.Pos, _player);
        _enemy.Position = SpritePos(_s.Enemy.Pos, _enemy);
        _enemy.Visible = _s.Enemy.Hp > 0;
        _move.Disabled = !on || _s.ActionsLeft < 1;
        _move.Text = _moving ? "Esc: cancelar" : "1 Andar";
        _attack.Disabled = !on || _s.ActionsLeft < 1 || _s.AttacksThisTurn >= _s.Rules.MaxAttacksPerTurn
                           || _s.Player.Pos.DistanceTo(_s.Enemy.Pos) > _s.Player.Stats.Range;
        _defend.Disabled = !on || _s.ActionsLeft < 1 || _s.Player.Defending;
        _end.Disabled = !on;
        _cursor.Visible &= _moving;
        foreach (var b in new[] { _move, _attack, _defend, _end })
            b.Visible = on;
        _done.Visible = !on;
        if (!on)
            _done.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void Finish()
    {
        if (_s.Outcome == CombatOutcome.Cleansed)
        {
            _play.Life = _s.Player.Hp;
            _jogo.Call("mudar_variavel", _station.WinVar, true);
            _outerLog($"{_s.Enemy.Stats.Name} foi limpo.");
        }
        else
        {
            _play.Life = _s.Player.Stats.MaxHp;
            _outerLog("Você caiu. A Margarida te levanta: tente de novo.");
        }
        QueueFree();
    }

    private Vector2 CellPos(GridPos p) => _origin + new Vector2(p.X * Cell, p.Y * Cell);

    private GridPos? ToGrid(Vector2 screen)
    {
        var local = (screen - _origin) / Cell;
        return local.X < 0 || local.Y < 0 ? null : new GridPos((int)local.X, (int)local.Y);
    }

    private Vector2 SpritePos(GridPos p, TextureRect t)
    {
        var size = t.Texture?.GetSize() ?? new Vector2(Cell, Cell);
        return CellPos(p) + new Vector2((Cell - size.X) / 2, Cell - size.Y - 2);
    }

    private TextureRect Sprite(string reference, int frame, bool flip)
    {
        var t = new TextureRect { Texture = _kit.Frame(reference, frame), FlipH = flip, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(t);
        return t;
    }

    private Label Small(Vector2 pos, float width, Color color)
    {
        var l = new Label { Position = pos, Size = new Vector2(width, 11) };
        l.AddThemeFontSizeOverride("font_size", 9);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }

    private static Button Act(Container bar, string text, Action press)
    {
        var b = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        b.AddThemeFontSizeOverride("font_size", 9);
        b.Pressed += press;
        bar.AddChild(b);
        return b;
    }

    private void Freeze(bool on)
    {
        GetTree().Paused = on;   // o mapa para; as telas do Eras rodam (ProcessMode Always)
        if (_jogo.Call("jogador").AsGodotObject() is CanvasItem p && IsInstanceValid(p))
            p.Visible = !on;    // o tocado está na grade
    }
}

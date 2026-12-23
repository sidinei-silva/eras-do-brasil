#nullable enable
using System;
using Eras.Client.Hud;
using Eras.Core.Combat;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// A janela da luta (decision:combate_em_janela): moldura própria por cima do mapa, com título, campo com o cenário do
/// lugar, ações, a barra de 6 habilidades (3 da arma, 3 do ancestral), que só existe aqui, e o registro. Tudo passa pelo
/// core (CombatRules). Na vitória marca a variável da luta; na queda a vida volta cheia e dá para tentar de novo.
/// </summary>
public partial class CombatWindow : Control
{
    private static readonly Vector2 Frame = new(576, 324);

    private readonly Node _jogo;
    private readonly PlayState _play;
    private readonly CombatStation _station;
    private readonly UiKit _kit;
    private readonly HudConfig _hud;
    private readonly Action<string> _outerLog;
    private CombatState _s;
    private CombatField _field = null!;
    private Label _turn = null!;
    private GameLog _log = null!;
    private Control _skills = null!;
    private bool _over;
    private Button _attack = null!, _defend = null!, _shift = null!, _end = null!, _done = null!;

    public CombatWindow(Node jogo, PlayState play, CombatStation station, UiKit kit, HudConfig hud, Action<string> log)
    {
        _jogo = jogo;
        _play = play;
        _station = station;
        _kit = kit;
        _hud = hud;
        _outerLog = log;
        var (you, hp) = play.Fighter();
        _s = CombatRules.Start(play.Rules, you, station.PlayerRow, play.Content.Enemy(station.Enemy), station.EnemyRow, (ulong)Time.GetTicksUsec());
        _s = _s with { Player = _s.Player with { Hp = hp } };
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = new Color(ErasTheme.Ink, 0.55f), MouseFilter = MouseFilterEnum.Stop });
        var panel = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        panel.Position = (new Vector2(640, 360) - Frame) / 2;
        panel.Size = Frame;
        AddChild(panel);

        var title = Text(panel, new Vector2(12, 5), 300, ErasTheme.Gold, 11);
        title.Text = $"{_s.Enemy.Stats.Name} · {_station.Place}";
        _turn = Text(panel, new Vector2(Frame.X - 252, 6), 240, ErasTheme.Text, 9);
        _turn.HorizontalAlignment = HorizontalAlignment.Right;

        _field = new CombatField(_station, _kit) { Position = new Vector2(8, 24) };
        panel.AddChild(_field);

        const float y = 252;
        var acts = new GridContainer { Columns = 2, Position = new Vector2(10, y + 4), Size = new Vector2(168, 40) };
        acts.AddThemeConstantOverride("h_separation", 4);
        acts.AddThemeConstantOverride("v_separation", 4);
        panel.AddChild(acts);
        _attack = Act(acts, "Golpear (1)", () => Apply(CombatRules.Attack(_s)));
        _defend = Act(acts, "Defender (2)", () => Apply(CombatRules.Defend(_s)));
        _end = Act(acts, "Encerrar (3)", () => Apply(CombatRules.EndTurn(_s)));
        _shift = Act(acts, "Trocar (4)", () => Apply(CombatRules.Shift(_s)));
        _done = Act(acts, "Continuar", Finish);

        _skills = new Control { MouseFilter = MouseFilterEnum.Ignore };
        panel.AddChild(_skills);
        SkillBar(_skills, new Vector2(188, y));

        _log = new GameLog(5, 30, fromTop: true) { Position = new Vector2(372, y), Size = new Vector2(196, 66) };
        panel.AddChild(_log);
        _log.Add($"{_s.Enemy.Stats.Name} {CombatRules.IntentText(_s.EnemyIntent)}.");
        Freeze(true);
        Refresh();
        _attack.CallDeferred(Control.MethodName.GrabFocus);

        // a entrada: a janela abre do preto
        var veil = ErasTheme.Place(this, new ColorRect { Color = ErasTheme.Ink, MouseFilter = MouseFilterEnum.Ignore });
        var t = veil.CreateTween();
        t.TweenProperty(veil, "modulate:a", 0.0, 0.5);
        t.TweenCallback(Callable.From(veil.QueueFree));
    }

    public override void _ExitTree() => Freeze(false);

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k)
            return;
        Button? b = k.Keycode switch { Key.Key1 => _attack, Key.Key2 => _defend, Key.Key3 => _end, Key.Key4 => _shift, _ => null };
        if (b is not { Visible: true, Disabled: false })
            return;
        b.EmitSignal(BaseButton.SignalName.Pressed);
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Teste: joga a luta sozinho (golpeia até onde dá, defende com o que sobra) até acabar.</summary>
    public async void AutoPlay()
    {
        while (_s.Outcome == CombatOutcome.Ongoing)
        {
            await ToSignal(GetTree().CreateTimer(0.05), SceneTreeTimer.SignalName.Timeout);
            Apply(!_attack.Disabled ? CombatRules.Attack(_s) : !_defend.Disabled ? CombatRules.Defend(_s) : CombatRules.EndTurn(_s));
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
        _turn.Text = on ? $"Rodada {_s.Round} · sua vez · ações {_s.ActionsLeft}/{_s.Rules.PlayerActions}"
            : "Fim da luta";
        _field.Show(_s);
        int cost = CombatRules.ShiftCost(_s.Rules, _s.Player.Stats, _s.ShiftsThisTurn);
        _attack.Disabled = _s.ActionsLeft < 1 || _s.AttacksThisTurn >= _s.Rules.MaxAttacksPerTurn || !CombatRules.CanStrikeFrom(_s.Player);
        _defend.Disabled = _s.ActionsLeft < 1 || _s.Player.Defending;
        _shift.Disabled = _s.ActionsLeft < cost;
        _shift.TooltipText = $"Vai para {(_s.Player.Row == Row.Front ? "trás" : "a frente")}: {cost} ações";
        foreach (var b in new[] { _attack, _defend, _end })
            b.Visible = on;
        _shift.Visible = on && _station.AllowShift;
        _done.Visible = !on;
        _skills.Visible = on;
        if (!on && !_over)
        {
            _over = true;
            bool won = _s.Outcome == CombatOutcome.Cleansed;
            _field.ShowResult(ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin),
                (won ? $"{_s.Enemy.Stats.Name} foi limpo" : "Você caiu", won ? ErasTheme.Gold : ErasTheme.Warn),
                (won ? $"Sua vida: {_s.Player.Hp}/{_s.Player.Stats.MaxHp}" : "A vida volta cheia.", ErasTheme.Text),
                (won ? _station.Reward : "Tente de novo.", ErasTheme.Text));
        }
        if (!on)
            _done.CallDeferred(Control.MethodName.GrabFocus);
        else if (GetViewport().GuiGetFocusOwner() is Button { Disabled: true })
            _end.GrabFocus();
    }

    /// <summary>As 6 habilidades: a arma básica não traz nenhuma, e as do ancestral estão trancadas.</summary>
    private void SkillBar(Control panel, Vector2 at)
    {
        const int slot = 28, gap = 2;
        int weapon = _hud.SkillSlots - _hud.LockedSlots;
        for (int i = 0; i < _hud.SkillSlots; i++)
        {
            bool locked = i >= weapon;
            panel.AddChild(new TextureRect { Texture = _kit.Frame(_hud.SkillSlot, locked ? 1 : 0), Position = at + new Vector2(i * (slot + gap) - gap, 14), MouseFilter = MouseFilterEnum.Ignore });
        }
        Text(panel, at, 88, ErasTheme.Text, 9).Text = "Arma";
        Text(panel, at + new Vector2(weapon * (slot + gap), 0), 88, ErasTheme.Text, 9).Text = "Ancestral";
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

    private static Label Text(Control parent, Vector2 pos, float width, Color color, int size)
    {
        var l = new Label { Position = pos, Size = new Vector2(width, 12), MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        parent.AddChild(l);
        return l;
    }

    private static Button Act(Container bar, string text, Action press)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(82, 18) };
        b.AddThemeFontSizeOverride("font_size", 9);
        b.Pressed += press;
        bar.AddChild(b);
        return b;
    }

    private void Freeze(bool on) => GetTree().Paused = on;   // o mapa para; as telas do Eras rodam (ProcessMode Always)
}

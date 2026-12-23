#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Eras.Client.Hud;
using Eras.Core.Combat;
using Eras.Core.Dice;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// A luta na tela toda (decision:combate_em_janela, decision:grade_no_combate): o campo em grade à esquerda, o painel do
/// d20 à direita e, embaixo, as ações, a barra de 6 habilidades e o registro. Cada ação passa pelo core e volta como uma
/// lista de acontecimentos, mostrados um a um: o dado gira antes de o golpe valer.
/// </summary>
public partial class CombatWindow : Control
{
    private const int BottomY = 276;

    private readonly Node _jogo;
    private readonly PlayState _play;
    private readonly CombatStation _station;
    private readonly UiKit _kit;
    private readonly HudConfig _hud;
    private readonly Action<string> _outerLog;
    private readonly Stack<CombatState> _undo = new();   // só andanças sem dado: rolou, não volta
    private CombatState _s;
    private CombatField _field = null!;
    private RollView _roll = null!;
    private Label _turn = null!, _you = null!, _hint = null!;
    private GameLog _log = null!;
    private Button _attack = null!, _defend = null!, _end = null!, _back = null!;
    private bool _busy, _over, _hurry, _enemyTurn;

    public CombatWindow(Node jogo, PlayState play, CombatStation station, UiKit kit, HudConfig hud, Action<string> log)
    {
        _jogo = jogo;
        _play = play;
        _station = station;
        _kit = kit;
        _hud = hud;
        _outerLog = log;
        _s = station.Begin(play, (ulong)Time.GetTicksUsec());
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = ErasTheme.Panel, MouseFilter = MouseFilterEnum.Stop });

        var title = Text(new Vector2(8, 2), 240, ErasTheme.Gold, 11);
        title.Text = _station.Place;
        _turn = Text(new Vector2(240, 3), 200, ErasTheme.Text, 9);
        _turn.HorizontalAlignment = HorizontalAlignment.Right;

        _field = new CombatField(_station, _kit, _s.Field) { Position = new Vector2(8, 28) };
        _field.Clicked += OnCell;
        _field.Hovered += OnHover;
        AddChild(_field);

        var side = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        side.Position = new Vector2(450, 20);
        side.Size = new Vector2(184, 256);
        AddChild(side);
        _roll = new RollView(0.55f) { Position = new Vector2(0, 8) };
        side.AddChild(_roll);
        _roll.Idle("O dado decide cada golpe");

        _you = Text(new Vector2(8, BottomY + 2), 200, ErasTheme.Text, 9);
        var acts = new GridContainer { Columns = 2, Position = new Vector2(8, BottomY + 18) };
        acts.AddThemeConstantOverride("h_separation", 4);
        acts.AddThemeConstantOverride("v_separation", 4);
        AddChild(acts);
        _attack = Act(acts, "Golpear (1)", () => Strike(Nearest()));
        _defend = Act(acts, "Defender (2)", () => Do(CombatRules.Defend(_s)));
        _end = Act(acts, "Encerrar (3)", () => Do(CombatRules.EndTurn(_s)));
        _back = Act(acts, "Voltar (Z)", Undo);
        SkillBar(new Vector2(192, BottomY + 2));
        _hint = Text(new Vector2(8, BottomY + 63), 400, ErasTheme.Gold, 9);

        _log = new GameLog(5, 40, fromTop: true) { Position = new Vector2(392, BottomY + 2), Size = new Vector2(240, 78) };
        AddChild(_log);
        foreach (var e in _s.Enemies)
            _log.Add($"{e.Stats.Name} {CombatRules.IntentText(e)}.");
        GetTree().Paused = true;   // o mapa para; as telas do Eras rodam (ProcessMode Always)
        Refresh();
        _hint.Text = "Escolha onde começar (casas douradas) ou já ande e golpeie.";

        // a entrada: a luta abre do preto
        var veil = ErasTheme.Place(this, new ColorRect { Color = ErasTheme.Ink, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 100 });
        var t = veil.CreateTween();
        t.TweenProperty(veil, "modulate:a", 0.0, 0.5);
        t.TweenCallback(Callable.From(veil.QueueFree));
    }

    public override void _ExitTree() => GetTree().Paused = false;

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k)
            return;
        if (_busy)
        {
            _hurry |= k.Keycode is Key.Space or Key.Enter;
            return;
        }
        Button? b = k.Keycode switch { Key.Key1 => _attack, Key.Key2 => _defend, Key.Key3 => _end, Key.Z => _back, _ => null };
        if (b is not { Disabled: false } || _over)
            return;
        b.EmitSignal(BaseButton.SignalName.Pressed);
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Teste: joga a luta sozinho, lendo as intenções, até acabar.</summary>
    public async Task AutoPlay()
    {
        while (_s.Outcome == CombatOutcome.Ongoing)
            await Run(Simulation.Next(_s, FightPolicy.Reader));
        GD.Print($"ERAS luta {_s.Outcome} rodadas={_s.Round} vida={_s.Player.Hp}");
    }

    // --- escolhas do jogador ---

    private void OnCell(GridPos c)
    {
        if (_busy || _over)
            return;
        int enemy = EnemyAt(c);
        if (enemy >= 0)
            Strike(enemy);
        else if (CombatRules.StartCells(_s).Contains(c))
            Do(CombatRules.Place(_s, c));
        else
            Do(CombatRules.Move(_s, c));
    }

    /// <summary>Golpeia; se o alvo está longe e dá para chegar com 1 ação, anda antes.</summary>
    private async void Strike(int enemy)
    {
        if (_busy || enemy < 0)
            return;
        if (ApproachTo(enemy) is { } step)
        {
            await Run(CombatRules.Move(_s, step.to));
            if (_s.Outcome != CombatOutcome.Ongoing)
                return;
        }
        await Run(CombatRules.Attack(_s, enemy));
    }

    /// <summary>A casa mais perto de onde o golpe alcança; null se já alcança ou se não dá.</summary>
    private (GridPos to, int steps)? ApproachTo(int enemy)
    {
        var goal = _s.Enemies[enemy].Pos;
        int range = _s.Player.Stats.Range;
        if (goal.DistanceTo(_s.Player.Pos) <= range || _s.ActionsLeft < 2 || _s.AttacksThisTurn >= _s.Rules.MaxAttacksPerTurn)
            return null;
        var cells = CombatRules.Reachable(_s).Where(c => c.Key.DistanceTo(goal) <= range)
            .OrderBy(c => c.Value).ThenBy(c => Math.Abs(c.Key.Y - goal.Y)).ToList();
        return cells.Count == 0 ? null : (cells[0].Key, cells[0].Value);
    }

    private int Nearest() => Enumerable.Range(0, _s.Enemies.Length).Where(i => _s.Enemies[i].Up)
        .OrderBy(i => _s.Enemies[i].Pos.DistanceTo(_s.Player.Pos)).ThenBy(i => _s.Enemies[i].Hp).DefaultIfEmpty(-1).First();

    private int EnemyAt(GridPos c)
    {
        for (int i = 0; i < _s.Enemies.Length; i++)
            if (_s.Enemies[i].Up && _s.Enemies[i].Pos == c)
                return i;
        return -1;
    }

    private void Undo()
    {
        if (_busy || !_undo.TryPop(out var before))
            return;
        _s = before;
        Refresh();
    }

    private void OnHover(GridPos? cell)
    {
        if (_busy || _over)
            return;
        _hint.Text = cell is { } c ? Describe(c) : "";
    }

    private string Describe(GridPos c)
    {
        int i = EnemyAt(c);
        if (i >= 0)
        {
            var e = _s.Enemies[i];
            string who = $"{e.Stats.Name}: {CombatRules.IntentText(e)}. ";
            int modifier = _s.Player.Stats.AttackBonus - (_s.AttacksThisTurn > 0 ? _s.Rules.SecondAttackPenalty : 0);
            int defense = CombatRules.DefenseAgainst(_s, i + 1, 0);
            int hits = Enumerable.Range(1, 20).Count(n => Check.DegreeOf(n, modifier, defense) >= Degree.Success);
            string odds = $"d20 {(modifier < 0 ? "-" : "+")} {Math.Abs(modifier)} contra Defesa {defense}: {hits * 5}%";
            if (_s.AttacksThisTurn >= _s.Rules.MaxAttacksPerTurn || _s.ActionsLeft < 1)
                return who + "Sem golpes neste turno.";
            if (e.Pos.DistanceTo(_s.Player.Pos) <= _s.Player.Stats.Range)
                return $"{who}Golpear, 1 ação. {odds}";
            return ApproachTo(i) is null ? who + "Longe demais." : $"{who}Andar e golpear, 2 ações. {odds}";
        }
        if (CombatRules.StartCells(_s).Contains(c))
            return "Começar aqui, de graça.";
        if (_s.ActionsLeft < 1 || !CombatRules.Reachable(_s).TryGetValue(c, out int steps))
            return "";
        bool provokes = steps > 1 && _s.Enemies.Any(e => e.Up && e.Stats.Opportunity && !e.ReactionUsed && e.Pos.DistanceTo(_s.Player.Pos) == 1);
        return (steps == 1 ? "Passo, 1 ação." : $"Andar {steps} casas, 1 ação.") + (provokes ? " Provoca ataque de oportunidade." : "")
               + (_s.Enemies.Any(e => e.Up && e.Marked.Contains(c)) ? " Casa do bote!" : "");
    }

    // --- mostrar o que aconteceu ---

    private async void Do(CombatStep step) => await Run(step);

    private async Task Run(CombatStep step)
    {
        if (_busy)
            return;
        if (!step.Ok)
        {
            _hint.Text = step.Events[0].Text;
            return;
        }
        _busy = true;
        _hurry = false;
        if (step.Events.All(e => e.Roll == null && e.Damage == 0) && step.State.Round == _s.Round && step.Events.Any(e => e.To != null))
            _undo.Push(_s);
        else
            _undo.Clear();
        _hint.Text = "";
        _field.Close();
        Buttons();
        _enemyTurn = step.State.Round != _s.Round || step.State.Outcome == CombatOutcome.Fallen;
        if (_enemyTurn)
            _turn.Text = $"Rodada {_s.Round} · vez dos inimigos";
        foreach (var e in step.Events)
        {
            await Show(e);
            if (!IsInstanceValid(this) || !IsInsideTree())
                return;
        }
        _s = step.State;
        _busy = false;
        Refresh();
    }

    private async Task Show(CombatEvent e)
    {
        _log.Add(e.Text);
        if (_enemyTurn && e.Actor > 0)
            _field.Land(e.Actor);   // o bote é a primeira coisa que ele faz no turno
        if (e.To is { } to)
        {
            await ToSignal(_field[e.Actor].Walk(to, 0.28f), Tween.SignalName.Finished);
            return;
        }
        if (e.Roll == null && e.Damage == 0)
        {
            if (e.Victim >= 0)
                _field[e.Victim].Fall();
            if (e.Actor >= 0 || e.Victim >= 0)
                await Wait(0.45);
            return;
        }
        string actor = e.Actor == 0 ? "Seu golpe" : NameOf(e.Actor);
        if (e.Roll != null)
            await _roll.ShowAttack(actor, e.Roll, againstYou: e.Victim == 0);
        else
            _roll.Clear("Bote: não rola acerto");
        _field[e.Actor].Lunge(CombatField.At(e.Victim == 0 ? _s.Player.Pos : _s.Enemies[e.Victim - 1].Pos));
        if (e.Damage > 0)
        {
            _roll.ShowDamage(e.DamageDice, e.Damage);
            _field[e.Victim].Hit(e.Damage);
            ShowLife(_field[0].Hp);
        }
        else
            _field[e.Victim].Miss();
        await Wait(1.0);
    }

    /// <summary>Espera, ou passa logo se o jogador apertou Espaço ou Enter.</summary>
    private async Task Wait(double seconds)
    {
        double end = Time.GetTicksMsec() + seconds * 1000;
        while (!_hurry && Time.GetTicksMsec() < end)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private string NameOf(int fighter) => _s.Enemies[fighter - 1].Stats.Name;

    private void Refresh()
    {
        bool on = _s.Outcome == CombatOutcome.Ongoing;
        _turn.Text = on ? $"Rodada {_s.Round} · sua vez · ações {_s.ActionsLeft}/{_s.Rules.PlayerActions}" : "Fim da luta";
        _field.Sync(_s, on);
        ShowLife(_s.Player.Hp);
        Buttons();
        if (on)
        {
            if (_s.Enemies.Any(e => e.Up && e.Marked.Contains(_s.Player.Pos)))
                _hint.Text = "Você está na linha do bote: saia das casas marcadas.";
            else if (_s.ActionsLeft == 0)
                _hint.Text = "Sem ações: encerre o turno.";
        }
        else if (!_over)
            End();
    }

    private void ShowLife(int hp)
    {
        bool flanked = CombatRules.IsFlanked(_s);
        int defense = _s.Player.Stats.Defense + (_s.Player.Defending ? _s.Rules.DefendBonus : 0) - (flanked ? _s.Rules.FlankPenalty : 0);
        _you.Text = $"Você: vida {hp}/{_s.Player.Stats.MaxHp} · Defesa {defense}" + (flanked ? " (cercado)" : "");
    }

    private void Buttons()
    {
        bool open = !_busy && _s.Outcome == CombatOutcome.Ongoing;
        int near = open ? Nearest() : -1;
        _attack.Disabled = !open || _s.ActionsLeft < 1 || _s.AttacksThisTurn >= _s.Rules.MaxAttacksPerTurn || near < 0
            || _s.Enemies[near].Pos.DistanceTo(_s.Player.Pos) > _s.Player.Stats.Range && ApproachTo(near) is null;
        _defend.Disabled = !open || _s.ActionsLeft < 1 || _s.Player.Defending;
        _end.Disabled = !open;
        _back.Disabled = !open || _undo.Count == 0;
    }

    /// <summary>O quadro do resultado no meio do campo, com o botão de continuar nele.</summary>
    private void End()
    {
        _over = true;
        bool won = _s.Outcome == CombatOutcome.Cleansed;
        var box = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        box.Size = new Vector2(208, 92);
        box.Position = new Vector2(8, 28) + ((CombatField.FieldSize - box.Size) / 2).Floor();
        box.ZIndex = 50;
        AddChild(box);
        var lines = new (string text, Color color, int size)[]
        {
            (won ? "Vitória" : "Você caiu", won ? ErasTheme.Gold : ErasTheme.Warn, 14),
            (won ? $"Sua vida: {_s.Player.Hp}/{_s.Player.Stats.MaxHp}" : "A vida volta cheia.", ErasTheme.Text, 9),
            (won ? _station.Reward : "Tente de novo.", ErasTheme.Text, 9)
        };
        float y = 8;
        foreach (var (text, color, size) in lines)
        {
            var l = CombatField.Text(size, color, box.Size.X);
            l.Text = text;
            l.Position = new Vector2(0, y);
            box.AddChild(l);
            y += size + 7;
        }
        var go = new Button { Text = "Continuar", Position = new Vector2(63, 66), CustomMinimumSize = new Vector2(82, 18) };
        go.AddThemeFontSizeOverride("font_size", 9);
        go.Pressed += Finish;
        box.AddChild(go);
        go.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>As 6 habilidades: a arma básica não traz nenhuma, e as do ancestral estão trancadas.</summary>
    private void SkillBar(Vector2 at)
    {
        const int slot = 28, gap = 2;
        int weapon = _hud.SkillSlots - _hud.LockedSlots;
        for (int i = 0; i < _hud.SkillSlots; i++)
            AddChild(new TextureRect { Texture = _kit.Frame(_hud.SkillSlot, i >= weapon ? 1 : 0), Position = at + new Vector2(i * (slot + gap), 16), MouseFilter = MouseFilterEnum.Ignore });
        Text(at, 88, ErasTheme.Text, 9).Text = "Arma";
        Text(at + new Vector2(weapon * (slot + gap), 0), 88, ErasTheme.Text, 9).Text = "Ancestral";
    }

    public void Finish()
    {
        if (_s.Outcome == CombatOutcome.Cleansed)
        {
            _play.Life = _s.Player.Hp;
            _jogo.Call("mudar_variavel", _station.WinVar, true);
            _outerLog("Você venceu a luta.");
        }
        else
        {
            _play.Life = _s.Player.Stats.MaxHp;
            _outerLog("Você caiu. A Margarida te levanta: tente de novo.");
        }
        QueueFree();
    }

    private Label Text(Vector2 pos, float width, Color color, int size)
    {
        var l = new Label { Position = pos, Size = new Vector2(width, 12), MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        AddChild(l);
        return l;
    }

    private static Button Act(Container bar, string text, Action press)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(82, 18), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", 9);
        b.Pressed += press;
        bar.AddChild(b);
        return b;
    }
}

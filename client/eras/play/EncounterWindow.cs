#nullable enable
using System;
using System.Linq;
using Eras.Client.Hud;
using Eras.Core.Combat;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// Antes da luta: quem é o inimigo e o risco, com Lutar e Voltar. O risco é a chance de vitória em lutas simuladas pelo
/// core com a vida e a arma de agora.
/// </summary>
public partial class EncounterWindow : Control
{
    private const int Fights = 200;

    private readonly PlayState _play;
    private readonly CombatStation _station;
    private readonly StationsConfig _cfg;
    private readonly UiKit _kit;
    private readonly HudConfig _hud;
    private readonly Action _accept;

    public EncounterWindow(PlayState play, CombatStation station, StationsConfig cfg, UiKit kit, HudConfig hud, Action accept)
    {
        _play = play;
        _station = station;
        _cfg = cfg;
        _kit = kit;
        _hud = hud;
        _accept = accept;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        ErasTheme.Place(this, new ColorRect { Color = new Color(ErasTheme.Ink, 0.5f) });
        const int w = 240, h = 116;
        var panel = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        panel.Position = new Vector2((640 - w) / 2, (360 - h) / 2);
        panel.Size = new Vector2(w, h);
        AddChild(panel);

        var (you, hp) = _play.Fighter();
        // o risco de quem repete o mesmo turno; ler a intenção dos inimigos melhora a chance
        var (wins, fights, _) = Simulation.RunFights(seed => _station.Begin(_play, seed), Fights, FightPolicy.Fixed);
        int chance = wins * 100 / fights;
        var (risk, color) = chance >= _cfg.RiskLow ? ("baixo", ErasTheme.Text)
            : chance >= _cfg.RiskMedium ? ("médio", ErasTheme.Gold) : ("alto", ErasTheme.Warn);

        panel.AddChild(new TextureRect { Texture = _kit.Frame(_station.Enemies[0].Sprite, _station.Enemies[0].Frames[0]), FlipH = true, Position = new Vector2(10, 14) });
        Line(panel, string.Join(", ", _station.Enemies.GroupBy(e => e.Enemy).Select(g => (g.Count() > 1 ? g.Count() + "× " : "") + _play.Content.Enemy(g.Key).Name)), 10, ErasTheme.Gold, 11);
        Line(panel, _station.Place, 26, ErasTheme.Text, 9);
        Line(panel, _station.Enemies.Length == 1 ? $"Vida {_play.Content.Enemy(_station.Enemies[0].Enemy).MaxHp} · Defesa {_play.Content.Enemy(_station.Enemies[0].Enemy).Defense}" : $"{_station.Enemies.Length} inimigos", 42, ErasTheme.Text, 9);
        Line(panel, $"Sua vida {hp}/{you.MaxHp}", 54, ErasTheme.Text, 9);
        Line(panel, "Risco: " + risk, 66, color, 9);

        var buttons = new HBoxContainer { Position = new Vector2(12, h - 28), Size = new Vector2(w - 24, 18) };
        buttons.AddThemeConstantOverride("separation", 6);
        var fight = new Button { Text = "Lutar", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        fight.Pressed += Accept;
        var back = new Button { Text = "Voltar", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        back.Pressed += Close;
        buttons.AddChild(fight);
        buttons.AddChild(back);
        panel.AddChild(buttons);
        fight.CallDeferred(Control.MethodName.GrabFocus);
        GetTree().Paused = true;
    }

    public void Accept()
    {
        QueueFree();
        _accept();
    }

    private void Close()
    {
        GetTree().Paused = false;
        QueueFree();
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
            return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private static void Line(Control parent, string text, int y, Color color, int size)
    {
        var l = new Label { Text = text, Position = new Vector2(86, y), Size = new Vector2(146, 12) };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        parent.AddChild(l);
    }
}

#nullable enable
using System;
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

        var enemy = _play.Content.Enemy(_station.Enemy);
        var (you, hp) = _play.Fighter();
        var (wins, fights, _) = Simulation.RunFights(_play.Rules, you, enemy, Fights, FightPolicy.Careful, playerHp: hp);
        int chance = wins * 100 / fights;
        var (risk, color) = chance >= _cfg.RiskLow ? ("baixo", ErasTheme.Text)
            : chance >= _cfg.RiskMedium ? ("médio", ErasTheme.Gold) : ("alto", ErasTheme.Warn);

        panel.AddChild(new TextureRect { Texture = _kit.Frame(_station.EnemySprite, _station.EnemyFrames[0]), FlipH = true, Position = new Vector2(10, 14) });
        Line(panel, enemy.Name, 10, ErasTheme.Gold, 11);
        Line(panel, _station.Place, 26, ErasTheme.Text, 9);
        Line(panel, $"Vida {enemy.MaxHp} · Defesa {enemy.Defense}", 42, ErasTheme.Text, 9);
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

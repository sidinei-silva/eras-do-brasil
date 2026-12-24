#nullable enable
using System;
using Eras.Client.Hud;
using Eras.Core.Dice;
using Eras.Core.Items;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// A coleta de um ponto do mapa: o teste de d20 aparece num quadro pequeno e o grau diz quanto rendeu. O mapa já deu 1
/// (o ponto nunca rende menos); aqui entra o resto. Fecha sozinha, ou com qualquer tecla depois do resultado.
/// </summary>
public partial class GatherWindow : Control
{
    private readonly PlayState _play;
    private readonly string _item;
    private readonly UiKit _kit;
    private readonly HudConfig _hud;
    private readonly Action<string> _log;
    private bool _shown;

    public GatherWindow(PlayState play, string item, UiKit kit, HudConfig hud, Action<string> log)
    {
        _play = play;
        _item = item;
        _kit = kit;
        _hud = hud;
        _log = log;
    }

    public override async void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = ErasTheme.Build();
        MouseFilter = MouseFilterEnum.Stop;
        GetTree().Paused = true;
        var panel = ErasTheme.Panel9(_kit.Frame(_hud.Panel), _hud.PanelMargin);
        panel.Size = new Vector2(RollView.ViewSize.X + 8, 208);
        panel.Position = ((new Vector2(640, 360) - panel.Size) / 2).Floor();
        AddChild(panel);
        var view = new RollView(0.6f) { Position = new Vector2(4, 2) };
        panel.AddChild(view);

        // Sabedoria Ancestral só vem de equipamento, e a arma básica não dá: por enquanto, zero
        var (roll, amount, _) = Gathering.Gather(_play.Rules, 0, new Rng((ulong)Time.GetTicksUsec(), 0));
        if (amount > 1)
            _play.WriteInventory(_play.ReadInventory().Add(_item, amount - 1));
        string name = _play.ItemName(_item);
        await view.ShowCheck("Coleta: " + name, roll);
        Sound.Play("coleta_" + _item);
        view.ShowResult($"+{amount} {name}");
        _log($"Coleta: d20 {roll.Sum} contra CD {roll.Target}. +{amount} {name}");
        _shown = true;
        await ToSignal(GetTree().CreateTimer(1.4), SceneTreeTimer.SignalName.Timeout);
        Close();
    }

    public override void _Input(InputEvent e)
    {
        if (!_shown || e is not (InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true }))
            return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    public override void _ExitTree() => GetTree().Paused = false;

    private void Close()
    {
        if (IsInstanceValid(this) && !IsQueuedForDeletion())
            QueueFree();
    }
}

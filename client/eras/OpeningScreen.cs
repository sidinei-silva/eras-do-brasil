#nullable enable
using System;
using Godot;

namespace Eras.Client;

/// <summary>
/// A abertura antes do menu: o vídeo do cordel, cortado antes do "EM BREVE" do fim; depois o preto e a frase
/// "E então você acordou.". Enter, Esc ou clique pulam direto para a frase.
/// </summary>
public partial class OpeningScreen : Control
{
    public event Action? Finished;

    private readonly OpeningConfig _cfg;
    private readonly string _videoPath;
    private readonly double _seek;
    private VideoStreamPlayer? _player;
    private Label _wake = null!;
    private bool _waking;

    public OpeningScreen(OpeningConfig cfg, string videoPath, double seek = 0)
    {
        _cfg = cfg;
        _videoPath = videoPath;
        _seek = seek;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ErasTheme.Place(this, new ColorRect { Color = Colors.Black });
        if (_videoPath != "")
        {
            _player = ErasTheme.Place(this, new VideoStreamPlayer { Stream = new VideoStreamTheora { File = _videoPath }, Expand = true });
            _player.Play();
            if (_seek > 0)
                _player.StreamPosition = _seek;
            _player.Finished += Wake;
        }
        _wake = new Label
        {
            Text = _cfg.WakeText, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Modulate = new Color(1, 1, 1, 0)
        };
        _wake.AddThemeFontSizeOverride("font_size", 14);
        _wake.AddThemeColorOverride("font_color", ErasTheme.Text);
        ErasTheme.Place(this, _wake);
        if (_player == null)
            Wake();
    }

    public override void _Process(double delta)
    {
        if (!_waking && _player != null && _player.StreamPosition >= _cfg.CutSeconds)
            Wake();
    }

    public override void _Input(InputEvent e)
    {
        bool skip = e is InputEventKey { Pressed: true, Echo: false } k && (k.Keycode is Key.Enter or Key.KpEnter or Key.Escape or Key.Space)
                    || e is InputEventMouseButton { Pressed: true };
        if (!skip)
            return;
        GetViewport().SetInputAsHandled();
        if (!_waking)
            Wake();
        else
            Finished?.Invoke();
    }

    /// <summary>O vídeo some no preto, a frase aparece, fica e some; aí o menu.</summary>
    private void Wake()
    {
        if (_waking)
            return;
        _waking = true;
        var tw = CreateTween();
        if (_player != null)
            tw.TweenProperty(_player, "modulate", new Color(0, 0, 0, 1), 0.8);
        tw.TweenCallback(Callable.From(() => _player?.Stop()));
        tw.TweenProperty(_wake, "modulate:a", 1.0, 1.0);
        tw.TweenInterval(2.2);
        tw.TweenProperty(_wake, "modulate:a", 0.0, 0.8);
        tw.TweenCallback(Callable.From(() => Finished?.Invoke()));
    }
}

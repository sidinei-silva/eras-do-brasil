#nullable enable
using Godot;

namespace Eras.Client.Hud;

/// <summary>O registro de mensagens no canto inferior esquerdo: cada linha some sozinha depois de alguns segundos.</summary>
public partial class GameLog : VBoxContainer
{
    private readonly int _max;
    private readonly double _seconds;

    public GameLog(int maxLines, double seconds, bool fromTop = false)
    {
        _max = maxLines;
        _seconds = seconds;
        Alignment = fromTop ? AlignmentMode.Begin : AlignmentMode.End;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 0);
    }

    public void Add(string text)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", 9);
        l.AddThemeColorOverride("font_outline_color", ErasTheme.Ink);
        l.AddThemeConstantOverride("outline_size", 3);
        AddChild(l);
        while (GetChildCount() > _max)
        {
            var old = GetChild(0);
            RemoveChild(old);
            old.QueueFree();
        }
        var tw = l.CreateTween();
        tw.TweenInterval(_seconds);
        tw.TweenProperty(l, "modulate:a", 0.0, 0.6);
        tw.TweenCallback(Callable.From(l.QueueFree));
    }
}

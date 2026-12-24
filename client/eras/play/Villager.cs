#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// Uma pessoa do mapa em movimento: cumpre a rotina, para quando o jogador chega perto e fala num balão. O desenho, a
/// sombra e a ordem na tela são os do objeto que a IDE montou; o gatilho dele, se houver, anda junto.
/// </summary>
public sealed class Villager
{
    private const int FontSize = 8, LineWidth = 120;

    private readonly LifePerson _cfg;
    private readonly Node2D _node;
    private readonly AnimatedSprite2D _art;
    private readonly Func<string, bool> _holds;
    private readonly Godot.Collections.Dictionary? _trigger;
    private readonly Rect2 _triggerBox;
    private readonly Label _balloon;
    private readonly Queue<Vector2> _path = new();
    private LifeRoutine _routine;
    private int _stop, _said;
    private double _wait, _talk;
    private bool _met;
    private string _facing;

    public string Id => _cfg.Object;
    public Vector2 Position => _node.Position;
    public bool Talking => _talk > 0;

    /// <summary>Parada num ponto da rotina, e não no meio do caminho.</summary>
    public bool Resting => _path.Count == 0;

    public Villager(LifePerson cfg, Node2D node, AnimatedSprite2D art, Godot.Collections.Dictionary? trigger, Func<string, bool> holds)
    {
        (_cfg, _node, _art, _trigger, _holds) = (cfg, node, art, trigger, holds);
        _routine = Pick();
        var first = _routine.Stops[0];
        if (trigger != null)
            _triggerBox = new Rect2(trigger["rect"].AsRect2().Position - node.Position, trigger["rect"].AsRect2().Size);
        MoveTo(first.Points[^1]);
        (_wait, _facing) = (first.Seconds, first.Facing);
        _balloon = new Label { ZIndex = 90, Visible = false, HorizontalAlignment = HorizontalAlignment.Center };
        _balloon.AddThemeFontSizeOverride("font_size", FontSize);
        _balloon.AddThemeColorOverride("font_color", ErasTheme.Text);
        _balloon.AddThemeConstantOverride("line_spacing", 0);
        _balloon.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = new Color(ErasTheme.Ink, 0.88f), ContentMarginLeft = 5, ContentMarginRight = 5, ContentMarginTop = 2, ContentMarginBottom = 3
        });
        node.AddChild(_balloon);
    }

    public void Step(double delta, Vector2 player, LifeConfig life)
    {
        if (_talk > 0 && (_talk -= delta) <= 0)
            _balloon.Visible = false;
        float away = player.DistanceTo(_node.Position);
        if (away > life.Hear * 1.5f)
            _met = false;
        else if (away < life.Hear && !_met && !Talking)
        {
            _met = true;
            Say(Next(), life.Seconds);
        }
        if (away < life.Hold)
        {
            if (Mathf.Abs(player.X - _node.Position.X) > 6)
                _facing = player.X < _node.Position.X ? "left" : "right";
            Show("idle");
            return;                                // espera o jogador: a rotina continua de onde parou
        }
        if (_path.Count > 0)
            Walk(delta);
        else if ((_wait -= delta) <= 0)
            Leave();
        else
            Show("idle");
    }

    public void Say(string text, float seconds)
    {
        _balloon.Text = Break(text);
        _balloon.Size = Vector2.Zero;              // encolhe até o texto
        _balloon.Visible = true;
        var size = _balloon.GetMinimumSize();
        float top = (_node.GetViewport().GetCanvasTransform().AffineInverse() * Vector2.Zero).Y + 4 - _node.GlobalPosition.Y;
        _balloon.Position = new Vector2(-size.X / 2, Mathf.Max(top, -62 - size.Y)).Round();   // não passa do alto da tela
        _talk = seconds;
    }

    /// <summary>Quebra a fala em linhas de até LineWidth px, sem partir palavra.</summary>
    private string Break(string text)
    {
        var font = _balloon.GetThemeFont("font");
        string done = "", line = "";
        foreach (var word in text.Split(' '))
        {
            string longer = line == "" ? word : line + " " + word;
            if (line != "" && font.GetStringSize(longer, fontSize: FontSize).X > LineWidth)
                (done, longer) = (done + line + "\n", word);
            line = longer;
        }
        return done + line;
    }

    public void Hush() => (_talk, _balloon.Visible) = (0, false);

    private string Next()
    {
        var text = _cfg.Lines.Last(l => _holds(l.When)).Text;
        return text[_said++ % text.Length];
    }

    private LifeRoutine Pick() => _cfg.Routines.Last(r => _holds(r.When));

    /// <summary>Acabou o tempo da parada: sai para a próxima; no fim da volta, escolhe a rotina de novo.</summary>
    private void Leave()
    {
        if (++_stop >= _routine.Stops.Length)
            (_stop, _routine) = (0, Pick());
        foreach (var p in _routine.Stops[_stop].Points)
            _path.Enqueue(p);
    }

    private void Walk(double delta)
    {
        var to = _path.Peek() - _node.Position;
        float step = _cfg.Speed * (float)delta;
        if (to.Length() <= step)
        {
            MoveTo(_path.Dequeue());
            if (_path.Count == 0)
                (_wait, _facing) = (_routine.Stops[_stop].Seconds, _routine.Stops[_stop].Facing);
            return;
        }
        MoveTo(_node.Position + to.Normalized() * step);
        _facing = Mathf.Abs(to.X) >= Mathf.Abs(to.Y) ? to.X < 0 ? "left" : "right" : to.Y < 0 ? "up" : "down";
        Show("walk");
    }

    private void MoveTo(Vector2 at)
    {
        _node.Position = at;
        if (_trigger != null)
            _trigger["rect"] = new Rect2(at + _triggerBox.Position, _triggerBox.Size);
    }

    /// <summary>A animação do lado certo; folha de um lado só (o artesão) usa a tag sem direção.</summary>
    private void Show(string what)
    {
        bool side = _facing is "left" or "right";
        string name = what + "_" + (side ? "side" : _facing);
        if (!_art.SpriteFrames.HasAnimation(name))
            name = what;
        if (_art.Animation != name)
            _art.Play(name);
        if (side)
            _art.FlipH = _facing == "left";
        else
            _art.FlipH = false;
    }
}

#nullable enable
using System;
using Godot;

namespace Eras.Client.Play;

/// <summary>A faísca do impacto, em pixels inteiros: um clarão em cruz e lascas que voam na direção do golpe. Some sozinha.</summary>
public partial class HitSpark : Node2D
{
    private const double Life = 0.34;

    private readonly (Vector2 speed, Color color, int size)[] _bits;
    private readonly bool _heavy;
    private double _t;

    public HitSpark(Vector2 way, bool heavy)
    {
        _heavy = heavy;
        _bits = new (Vector2, Color, int)[heavy ? 16 : 9];
        Color[] colors = [ErasTheme.Text, ErasTheme.Gold, ErasTheme.Warn];
        for (int i = 0; i < _bits.Length; i++)   // o leque é fixo: a faísca é a mesma em toda máquina
        {
            float angle = way.Angle() + Mathf.Sin(i * 2.4f) * 1.1f, speed = 55 + i * 37 % 80 + (heavy ? 40 : 0);
            _bits[i] = (Vector2.FromAngle(angle) * speed, colors[i % 3], i % 4 == 0 ? 2 : 1);
        }
    }

    public override void _Process(double delta)
    {
        _t += delta;
        QueueRedraw();
        if (_t >= Life)
            QueueFree();
    }

    public override void _Draw()
    {
        if (_t < 0.09)
        {
            int r = (_heavy ? 13 : 8) - (int)(_t * 60);
            foreach (var (w, h) in new[] { (r, 1), (1, r), (r / 2, 2), (2, r / 2) })
                DrawRect(new Rect2(-w, -h, w * 2, h * 2), ErasTheme.Text);
        }
        float t = (float)_t;
        foreach (var (speed, color, size) in _bits)
        {
            var p = (speed * t * (1.4f - t) + new Vector2(0, 160 * t * t)).Round();
            DrawRect(new Rect2(p, Vector2.One * (t > Life * 0.6 ? 1 : size)), color);
        }
    }
}

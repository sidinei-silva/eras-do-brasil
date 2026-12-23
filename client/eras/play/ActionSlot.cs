#nullable enable
using System;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// Um espaço da barra da luta: o ícone, a tecla em cima e o custo em losangos embaixo (um por ação). Apagado quando não
/// dá para usar. Só mostra e avisa; quem decide é a janela.
/// </summary>
public partial class ActionSlot : Control
{
    private const int Slot = 28;

    private readonly Texture2D? _frame, _icon;
    private readonly string _key;
    private readonly int _cost;
    private bool _hover, _disabled, _active;

    public event Action? Pressed;

    /// <summary>O mouse entrou (true) ou saiu (false).</summary>
    public event Action<bool>? Hovered;

    public ActionSlot(Texture2D? frame, Texture2D? icon, string key, int cost)
    {
        _frame = frame;
        _icon = icon;
        _key = key;
        _cost = cost;
        Size = new Vector2(Slot, Slot);
    }

    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = value;
            QueueRedraw();
        }
    }

    /// <summary>Já está valendo (o contra-ataque preparado): moldura dourada, mesmo apagado.</summary>
    public bool Active
    {
        set
        {
            _active = value;
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        var k = CombatField.Text(8, ErasTheme.Dim, Slot);
        k.Text = _key;
        k.Position = new Vector2(0, -16);
        AddChild(k);
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public void Press()
    {
        if (!_disabled)
            Pressed?.Invoke();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            Press();
    }

    public override void _Draw()
    {
        var ink = new Color(1, 1, 1, _disabled ? 0.4f : 1);
        if (_frame != null)
            DrawTexture(_frame, Vector2.Zero, ink);
        if (_icon != null)
            DrawTexture(_icon, ((new Vector2(Slot, Slot) - _icon.GetSize()) / 2).Floor(), ink);
        if (_active || _hover && !_disabled)
            DrawRect(new Rect2(-0.5f, -0.5f, Slot + 1, Slot + 1), ErasTheme.Gold, false, 1);
        float x = Slot / 2f - (_cost - 1) * 4;
        for (int i = 0; i < _cost; i++)
            Diamond(this, new Vector2(x + i * 8, Slot + 6), new Color(ErasTheme.Gold, ink.A), true);
    }

    /// <summary>O losango de uma ação: cheio se dá para gastar, vazio se já foi.</summary>
    public static void Diamond(CanvasItem on, Vector2 at, Color color, bool full)
    {
        Vector2[] p = [at + new Vector2(0, -3), at + new Vector2(3, 0), at + new Vector2(0, 3), at + new Vector2(-3, 0)];
        if (full)
            on.DrawColoredPolygon(p, color);
        else
            on.DrawPolyline([.. p, p[0]], color, 1);
    }

    private void Hover(bool on)
    {
        _hover = on;
        QueueRedraw();
        Hovered?.Invoke(on);
    }
}

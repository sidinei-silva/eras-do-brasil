#nullable enable
using Godot;

namespace Eras.Client;

/// <summary>
/// O tema das telas do Eras no VMV (D7: painel escuro neutro, a escolha papel/madeira fica para a arte final).
/// Cores da paleta B3; a tela é 640×360, então as fontes são pequenas.
/// </summary>
public static class ErasTheme
{
    public static readonly Color Ink = new("#120e0c");
    public static readonly Color Panel = new("#1a1515");
    public static readonly Color Border = new("#5e4636");
    public static readonly Color Text = new("#e0d5b5");
    public static readonly Color Dim = new("#92735f");
    public static readonly Color Gold = new("#ffd58a");
    public static readonly Color Warn = new("#c4876a");   // falta material, intenção do inimigo
    public static readonly Color Shadow = new("#2b2230");
    public static readonly Color SlotBorder = new("#5c4a58");   // a moldura dos espaços do kit
    public static readonly Color Life = new("#c9402e");   // a vida na luta
    public static readonly Color Good = new("#b3a851");   // sucesso na rolagem

    public static Theme Build()
    {
        var t = new Theme { DefaultFontSize = 11 };
        StyleBoxFlat Box(Color bg, Color border) => new()
        {
            BgColor = bg, BorderColor = border, BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1,
            BorderWidthRight = 1, ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 3, ContentMarginBottom = 3
        };
        t.SetStylebox("normal", "Button", Box(new Color(Panel, 0.85f), Border));
        t.SetStylebox("hover", "Button", Box(new Color(Border, 0.9f), Gold));
        t.SetStylebox("focus", "Button", Box(new Color(Border, 0.9f), Gold));
        t.SetStylebox("pressed", "Button", Box(Ink, Gold));
        t.SetStylebox("disabled", "Button", Box(new Color(Panel, 0.5f), new Color(Border, 0.5f)));
        t.SetColor("font_color", "Button", Text);
        t.SetColor("font_hover_color", "Button", Gold);
        t.SetColor("font_focus_color", "Button", Gold);
        t.SetColor("font_pressed_color", "Button", Gold);
        t.SetColor("font_disabled_color", "Button", new Color("#a38468"));   // apagado, mas legível
        t.SetColor("font_color", "Label", Text);
        t.SetColor("font_color", "CheckBox", Text);
        t.SetStylebox("panel", "PanelContainer", Box(new Color(Panel, 0.92f), Border));
        return t;
    }

    /// <summary>
    /// Põe o filho no pai e estica entre as âncoras (0 a 1), sem margem. As âncoras têm de vir depois de o nó estar no
    /// pai: postas antes, o tamanho fica zero.
    /// </summary>
    public static T Place<T>(Control parent, T child, float left = 0, float top = 0, float right = 1, float bottom = 1) where T : Control
    {
        parent.AddChild(child);
        child.SetAnchor(Side.Left, left);
        child.SetAnchor(Side.Top, top);
        child.SetAnchor(Side.Right, right);
        child.SetAnchor(Side.Bottom, bottom);
        child.OffsetLeft = child.OffsetTop = child.OffsetRight = child.OffsetBottom = 0;
        return child;
    }

    /// <summary>O painel 9-slice do kit (ou um painel liso, se a peça não vier).</summary>
    public static Control Panel9(Texture2D? texture, int margin)
    {
        if (texture == null)
            return new Panel();
        return new NinePatchRect
        {
            Texture = texture, PatchMarginLeft = margin, PatchMarginTop = margin, PatchMarginRight = margin, PatchMarginBottom = margin
        };
    }
}

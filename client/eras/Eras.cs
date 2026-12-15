using Godot;

namespace Eras.Client;

/// <summary>
/// Autoload do Eras: liga o código C# do jogo ao jogo da IDE (o autoload <c>Jogo</c>, em <c>ide/jogo.gd</c>).
/// O mapa, o diálogo, os eventos e o salvar são do jogo da IDE; as telas e regras do Eras (combate, fabricação,
/// HUD, abertura) são daqui e chamam o <c>core</c>.
/// </summary>
public partial class Eras : Node
{
    public Node Jogo { get; private set; } = null!;

    public override void _Ready()
    {
        Jogo = GetNode("/root/Jogo");
        Jogo.Connect("pronto", Callable.From(() => GD.Print("ERAS C# pronto")));
    }
}

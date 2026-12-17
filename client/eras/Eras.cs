#nullable enable
using System.Linq;
using Godot;

namespace Eras.Client;

/// <summary>
/// Autoload do Eras: liga o código C# do jogo ao jogo da IDE (o autoload <c>Jogo</c>, em <c>ide/jogo.gd</c>).
/// O mapa, o diálogo, os eventos e o salvar são do jogo da IDE; as telas e regras do Eras (abertura, menu, combate,
/// fabricação, HUD) são daqui e chamam o <c>core</c>. O título é próprio (Jogo.titulo_proprio): na primeira vez toca a
/// abertura, depois o menu.
/// Para os testes: --eras-shot=arquivo.png e --eras-shot-after=segundos tiram uma foto e fecham;
/// --eras-seek=segundos começa o vídeo da abertura dali; --eras-skip-opening vai direto ao menu.
/// </summary>
public partial class Eras : Node
{
    public Node Jogo { get; private set; } = null!;

    private CanvasLayer _ui = null!;
    private OpeningConfig _cfg = null!;
    private bool _openingDone;

    public override void _Ready()
    {
        Jogo = GetNode("/root/Jogo");
        Jogo.Set("titulo_proprio", true);
        _cfg = OpeningConfig.Load();
        _ui = new CanvasLayer { Layer = 50 };
        AddChild(_ui);
        Options.Load();
        Jogo.Connect("pronto", Callable.From(() => GD.Print("ERAS C# pronto")));
        Jogo.Connect("titulo_aberto", Callable.From(OnTitle));
        _openingDone = Arg("eras-skip-opening") != null;
        if (Arg("eras-shot") is { } shot)
            GetTree().CreateTimer(double.Parse(Arg("eras-shot-after") ?? "3", System.Globalization.CultureInfo.InvariantCulture))
                .Timeout += () => TakeShot(shot);
    }

    private void OnTitle()
    {
        if (!_openingDone)
        {
            _openingDone = true;
            var seek = double.Parse(Arg("eras-seek") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            var opening = new OpeningScreen(_cfg, VideoFile(), seek);
            opening.Finished += () =>
            {
                opening.QueueFree();
                ShowMenu();
            };
            _ui.AddChild(opening);
            return;
        }
        ShowMenu();
    }

    private void ShowMenu() => _ui.AddChild(new TitleMenu(Jogo, _cfg, Background()));

    /// <summary>O vídeo da abertura gravado em user:// (o pacote pode ser um zip); "" se a ficha não tiver vídeo.</summary>
    private string VideoFile()
    {
        var path = Field(_cfg.Video, "video");
        if (path == "")
            return "";
        const string dest = "user://abertura.ogv";
        var bytes = Jogo.Call("arquivo", path).AsByteArray();
        if (bytes.Length == 0)
            return "";
        if (!FileAccess.FileExists(dest) || FileAccess.GetFileAsBytes(dest).Length != bytes.Length)
        {
            using var f = FileAccess.Open(dest, FileAccess.ModeFlags.Write);
            f.StoreBuffer(bytes);
        }
        return dest;
    }

    /// <summary>O fundo do menu: a imagem da ficha em data/opening.json (Background), um quadro parado da abertura.</summary>
    private Texture2D? Background()
    {
        var path = Field(_cfg.Background, "file");
        var bytes = path == "" ? [] : Jogo.Call("arquivo", path).AsByteArray();
        var img = new Image();
        return bytes.Length > 0 && img.LoadPngFromBuffer(bytes) == Error.Ok ? ImageTexture.CreateFromImage(img) : null;
    }

    private string Field(string reference, string key)
    {
        var f = Jogo.Call("ficha", reference).AsGodotDictionary();
        return f.TryGetValue(key, out var v) ? v.AsString() : "";
    }

    private void TakeShot(string file)
    {
        GetViewport().GetTexture().GetImage().SavePng(file);
        GD.Print("ERAS foto " + file);
        GetTree().Quit();
    }

    private static string? Arg(string name)
    {
        foreach (var a in OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()))
        {
            if (a == "--" + name)
                return "";
            if (a.StartsWith("--" + name + "="))
                return a[(name.Length + 3)..];
        }
        return null;
    }
}

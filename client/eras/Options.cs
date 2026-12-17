#nullable enable
using Godot;

namespace Eras.Client;

/// <summary>As opções do jogador (volume e tela cheia), guardadas em user://opcoes.cfg e aplicadas ao abrir.</summary>
public static class Options
{
    private const string File = "user://opcoes.cfg";

    public static int Volume { get; private set; } = 80;
    public static bool Fullscreen { get; private set; }

    public static void Load()
    {
        var c = new ConfigFile();
        if (c.Load(File) == Error.Ok)
        {
            Volume = (int)c.GetValue("som", "volume", 80);
            Fullscreen = (bool)c.GetValue("tela", "cheia", false);
        }
        Apply();
    }

    public static void SetVolume(int v)
    {
        Volume = v;
        Apply();
        Save();
    }

    public static void SetFullscreen(bool on)
    {
        Fullscreen = on;
        Apply();
        Save();
    }

    private static void Apply()
    {
        AudioServer.SetBusVolumeDb(0, Volume <= 0 ? -80f : Mathf.LinearToDb(Volume / 100f));
        if (DisplayServer.GetName() != "headless")
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    private static void Save()
    {
        var c = new ConfigFile();
        c.SetValue("som", "volume", Volume);
        c.SetValue("tela", "cheia", Fullscreen);
        c.Save(File);
    }
}

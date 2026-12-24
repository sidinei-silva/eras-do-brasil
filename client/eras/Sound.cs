#nullable enable
using System.Collections.Generic;
using Godot;

namespace Eras.Client;

/// <summary>
/// Os sons do Eras: as fichas asset:som_&lt;nome&gt; do pacote, tocadas pelo nome. Efeitos se sobrepõem; o fundo (ambiente ou
/// música) é um por vez, com passagem suave. Som que falta no pacote é silêncio.
/// </summary>
public partial class Sound : Node
{
    private static Sound? _me;

    private readonly Node _jogo;
    private readonly Dictionary<string, AudioStream?> _cache = new();
    private AudioStreamPlayer? _back;
    private string _backName = "";

    public Sound(Node jogo)
    {
        _jogo = jogo;
        ProcessMode = ProcessModeEnum.Always;   // as telas do Eras tocam com o mapa parado
    }

    public override void _EnterTree()
    {
        _me = this;
        GetTree().NodeAdded += OnNode;
    }

    public override void _ExitTree()
    {
        GetTree().NodeAdded -= OnNode;
        _me = null;
    }

    /// <summary>Todo botão do Eras faz o mesmo clique.</summary>
    private void OnNode(Node n)
    {
        if (n is Button b)
            b.Pressed += () => Play("botao");
    }

    /// <summary>Toca o efeito; a altura varia um pouco para o mesmo som não cansar.</summary>
    public static void Play(string name, float vary = 0)
    {
        if (_me is not { } me || me.Stream("asset:som_" + name) is not { } s)
            return;
        var p = new AudioStreamPlayer { Stream = s, PitchScale = 1 + (GD.Randf() * 2 - 1) * vary };
        me.AddChild(p);
        p.Finished += p.QueueFree;
        p.Play();
    }

    /// <summary>Troca o fundo; "" silencia. A ficha é a referência inteira (asset:...).</summary>
    public static void Background(string reference, float db = 0)
    {
        if (_me is not { } me || me._backName == reference)
            return;
        me._backName = reference;
        if (me._back is { } old)
        {
            var fade = me.CreateTween();
            fade.TweenProperty(old, "volume_db", -50f, 1.2);
            fade.TweenCallback(Callable.From(old.QueueFree));
        }
        me._back = null;
        if (reference == "" || me.Stream(reference) is not { } s)
            return;
        var p = new AudioStreamPlayer { Stream = s, VolumeDb = -50 };
        p.Finished += () => p.Play();   // o laço
        me.AddChild(p);
        p.Play();
        me.CreateTween().TweenProperty(p, "volume_db", db, 1.5).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Expo);
        me._back = p;
    }

    private AudioStream? Stream(string reference)
    {
        if (_cache.TryGetValue(reference, out var hit))
            return hit;
        var f = _jogo.Call("ficha", reference).AsGodotDictionary();
        var path = f.TryGetValue("file", out var v) ? v.AsString() : "";
        var bytes = path == "" ? [] : _jogo.Call("arquivo", path).AsByteArray();
        return _cache[reference] = bytes.Length == 0 ? null : path.GetExtension() switch
        {
            "wav" => AudioStreamWav.LoadFromBuffer(bytes),
            "ogg" => AudioStreamOggVorbis.LoadFromBuffer(bytes),
            "mp3" => new AudioStreamMP3 { Data = bytes },
            _ => null
        };
    }
}

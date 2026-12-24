#nullable enable
using Eras.Client.Hud;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// Veste o tocado no mapa (decision:equipamento_sempre_visivel): troca a folha dos quadros que o player da IDE montou pela
/// do corpo com as cores da criação, a armadura e a arma. A sombra usa os mesmos quadros e muda junto.
/// Também dá o som dos passos.
/// </summary>
public partial class MapLook : Node
{
    private readonly Node _jogo;
    private readonly PlayState _play;
    private readonly HudConfig _cfg;
    private readonly UiKit _kit;
    private string _wearing = "";
    private ulong _on;

    public MapLook(Node jogo, PlayState play, HudConfig cfg, UiKit kit)
    {
        _jogo = jogo;
        _play = play;
        _cfg = cfg;
        _kit = kit;
        ProcessMode = ProcessModeEnum.Always;   // com a tela Personagem aberta, o mapa atrás já muda
    }

    public override void _Process(double delta)
    {
        if (_jogo.Call("jogador").AsGodotObject() is not Node2D player)
            return;
        var worn = _play.Worn;
        var key = worn.Key;
        if (player.GetInstanceId() == _on && key == _wearing)
            return;
        foreach (var child in player.GetChildren())
            if (child is AnimatedSprite2D { SpriteFrames: { } frames } body && _kit.DressedSheet(_cfg.Body, worn) is { } sheet)
            {
                Dress(frames, sheet);
                if (player.GetInstanceId() != _on)
                    body.FrameChanged += () => Step(body);
            }
        _on = player.GetInstanceId();
        _wearing = key;
    }

    /// <summary>O passo: nos quadros do andar em que o pé toca o chão.</summary>
    private static void Step(AnimatedSprite2D body)
    {
        if (body.Animation.ToString().StartsWith("walk") && body.Frame % 2 == 0)
            Sound.Play(body.Frame == 0 ? "passo_a" : "passo_b", 0.08f);
    }

    /// <summary>Uma cópia dos quadros com outra folha, para quem usa o mesmo corpo com outra roupa.</summary>
    public static SpriteFrames Copy(SpriteFrames frames, Texture2D sheet)
    {
        var own = (SpriteFrames)frames.Duplicate();
        Dress(own, sheet);
        return own;
    }

    private static void Dress(SpriteFrames frames, Texture2D sheet)
    {
        foreach (var name in frames.GetAnimationNames())
            for (int i = 0; i < frames.GetFrameCount(name); i++)
                if (frames.GetFrameTexture(name, i) is AtlasTexture at)
                    frames.SetFrame(name, i, new AtlasTexture { Atlas = sheet, Region = at.Region }, frames.GetFrameDuration(name, i));
    }
}

#nullable enable
using System.Collections.Generic;
using System.Linq;
using Eras.Client.Hud;
using Godot;

namespace Eras.Client.Play;

/// <summary>
/// O mundo vivo (system:mundo_vivo): dá rotina às pessoas do mapa aberto e as faz conversar entre si. Para com o jogo
/// pausado e cala durante um diálogo.
/// </summary>
public partial class MapLife : Node
{
    private readonly Node _jogo;
    private readonly HudConfig _hud;
    private readonly PlayState _play;
    private readonly UiKit _kit;
    private readonly LifeConfig _cfg = LifeConfig.Load();
    private readonly List<Villager> _people = [];
    private ulong _on;
    private LifeChat? _chat;
    private int _line;
    private double _pause;

    public MapLife(Node jogo, PlayState play, HudConfig hud, UiKit kit)
    {
        (_jogo, _play, _hud, _kit) = (jogo, play, hud, kit);
        ProcessMode = ProcessModeEnum.Pausable;
    }

    public override void _Process(double delta)
    {
        if (_jogo.Call("jogador").AsGodotObject() is not Node2D player || !IsInstanceValid(player))
        {
            _on = 0;
            _people.Clear();
            return;
        }
        if (player.GetInstanceId() != _on)
        {
            _on = player.GetInstanceId();
            Gather(player.GetParent());
        }
        if (!_jogo.Call("livre").AsBool())
        {
            foreach (var v in _people)
                v.Hush();
            return;
        }
        foreach (var v in _people)
            v.Step(delta, player.Position, _cfg);
        Chat(delta);
    }

    /// <summary>Acha no mapa os objetos das pessoas e veste os que usam o corpo do tocado.</summary>
    private void Gather(Node map)
    {
        _people.Clear();
        (_chat, _pause) = (null, _cfg.Chatter);
        // o gatilho de um objeto da IDE não segue o objeto: quem anda leva o dele (problema 019 da IDE)
        var triggers = _jogo.Get("principal").AsGodotObject().Get("gatilhos").AsGodotArray().Select(t => t.AsGodotDictionary()).ToList();
        foreach (var p in _cfg.People)
        {
            if (map.GetNodeOrNull<Node2D>(p.Object) is not { } node || node.GetChildren().OfType<AnimatedSprite2D>().FirstOrDefault() is not { } art)
                continue;
            if (p.Look.Length > 0 && _kit.DressedSheet(_hud.Body, new Outfit(p.Gear, _play.Look, p.Look)) is { } sheet)
            {
                var own = MapLook.Copy(art.SpriteFrames, sheet);   // os quadros vêm do mesmo lugar que os do jogador
                foreach (var body in node.FindChildren("*", "AnimatedSprite2D", true, false).Cast<AnimatedSprite2D>())
                    body.SpriteFrames = own;
            }
            _people.Add(new Villager(p, node, art, triggers.FirstOrDefault(t => t["id"].AsString() == p.Object), Holds));
        }
    }

    private bool Holds(string when) => when == "" || _jogo.Call("variavel", when).AsBool();

    /// <summary>Conversa de quem está parado perto; o jogador ouve de longe. Se alguém sai, a conversa acaba.</summary>
    private void Chat(double delta)
    {
        if (_chat == null)
        {
            if ((_pause -= delta) > 0 || _cfg.Chats.LastOrDefault(c => Holds(c.When)) is not { } next || !Together(next))
                return;
            (_chat, _line) = (next, 0);
        }
        if (_people.Any(v => v.Talking))
            return;
        if (_line >= _chat.Lines.Length || !Together(_chat))
        {
            (_chat, _pause) = (null, _cfg.Chatter);
            return;
        }
        var who = _people.First(v => v.Id == _chat.Lines[_line][0]);
        who.Say(_chat.Lines[_line++][1], _cfg.Seconds * 0.7f);
    }

    private bool Together(LifeChat chat)
    {
        var here = _people.Where(v => chat.Lines.Any(l => l[0] == v.Id)).ToList();
        return here.Count > 1 && here.All(v => v.Resting && v.Position.DistanceTo(here[0].Position) < 140);
    }
}

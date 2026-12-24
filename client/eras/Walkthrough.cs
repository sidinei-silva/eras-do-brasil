#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;
using Eras.Client.Play;
using Godot;

namespace Eras.Client;

/// <summary>
/// A prova da fatia 1 (--eras-prova=pasta): joga da abertura ao fim da primeira luta apertando teclas, como o jogador;
/// só a luta usa a jogada automática. Confere a missão e o estado em cada passo, grava as fotos e o prova.txt na pasta e fecha com
/// código 0 (tudo certo) ou 1. --eras-rapido=n acelera o jogo n vezes (para achar defeito; a prova é na velocidade normal). O caminho sai de uma grade com a física do mapa: serve com o mapa mudado.
/// </summary>
public partial class Walkthrough : Node
{
    private const int Cell = 16;
    private static readonly (string id, Vector2 at)[] Materials =
        [("galho", new(980, 420)), ("galho", new(1120, 560)), ("galho", new(1560, 300)), ("pedra", new(1180, 300)),
         ("fibra", new(1020, 300)), ("fibra", new(1320, 600)), ("fibra", new(1640, 480))];
    private static readonly Vector2 Path0 = new(1250, 708), Gate = new(2440, 734), Arena = new(2540, 580), Bag = new(2700, 440), Exit = new(2700, 256);

    private readonly Node _jogo;
    private readonly CanvasLayer _ui;
    private readonly string _dir;
    private int _fails, _shots;
    private double _slowest;

    public Walkthrough(Node jogo, CanvasLayer ui, string dir)
    {
        _jogo = jogo;
        _ui = ui;
        _dir = dir;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override async void _Ready()
    {
        try
        {
            await Play();
        }
        catch (Exception e)
        {
            Check(false, "parou: " + e.Message);
            await Shot("parou");
        }
        Say($"fim falhas={_fails}");
        GetTree().Quit(_fails == 0 ? 0 : 1);
    }

    private async Task Play()
    {
        // a prova salva no espaço 1: não pode passar por cima do jogo de alguém
        if (_jogo.Call("jogos_salvos").AsGodotArray().Count > 0)
            throw new InvalidOperationException("já há jogo salvo; rode com --saves= numa pasta vazia");

        // abertura, menu e criação
        await Until(() => Find<OpeningScreen>() != null, "a abertura abre");
        await Wait(6);
        await Shot("abertura");
        await Tap(Key.Enter);
        await Wait(2.4);
        await Shot("acordou");
        await Tap(Key.Enter);
        await Until(() => Find<TitleMenu>() != null, "o menu abre");
        await Wait(0.5);
        await Shot("menu");
        await Tap(Key.Enter);
        await Until(() => Find<CharacterCreation>() != null, "Novo jogo abre a criação de personagem");
        await Wait(0.3);
        foreach (char c in "Josefa")
            await Tap(Enum.Parse<Key>(char.ToUpper(c).ToString()), c);
        foreach (var k in new[] { Key.Down, Key.Right, Key.Right, Key.Down, Key.Right, Key.Down, Key.Right, Key.Down, Key.Left })
            await Tap(k);
        await Wait(0.2);
        await Shot("criacao");
        await Tap(Key.Enter);

        // s1: acordar e andar
        await Until(() => _jogo.Call("mapa").AsString() != "", "o mapa abre");
        await Wait(0.8);
        await Shot("acordar");
        Check(Str("$nome") == "Josefa", "o nome da criação fica na partida (" + Str("$nome") + ")");
        Check((Num("$pele"), Num("$camisa"), Num("$lenco"), Num("$calca")) == (4, 1, 1, 3), "as cores escolhidas com as setas ficam na partida");
        Colors("de frente");
        await Talk();
        Check(Step("s1"), "a missão começa no s1");
        await GoTo(Path0, 4);
        await Talk();
        Check(Step("s2"), "ver o material fecha o s1");

        // s2: coletar
        bool shot = false;
        foreach (var (item, at) in Materials)
        {
            int need = item == "pedra" ? 1 : 2;
            if (Num("$item_" + item) >= need)
                continue;
            double before = Num("$item_" + item);
            await Interact(at);
            await Until(() => Find<GatherWindow>() != null, "coletar " + item + " abre a rolagem");
            await Wait(1.6);
            if (!shot)
                await Shot("coleta");
            shot = true;
            await Until(() => Find<GatherWindow>() == null, "a rolagem fecha");
            await Talk();
            Check(Num("$item_" + item) > before, $"coletou {item} ({before} para {Num("$item_" + item)})");
        }
        Check(Step("s3"), "o material fecha o s2");

        // s3: o artesão
        await GoTo(Artisan() + new Vector2(-40, 0), 40);
        await Talk();
        await Interact(Artisan());
        await Until(() => Find<CraftingWindow>() != null, "falar com o Mestre Nonato abre a encomenda");
        await Wait(0.5);
        await Shot("artesao");
        await Tap(Key.Enter);
        await Wait(0.6);
        await Shot("facao");
        Check(Num("$item_facao_rustico") == 1 && Str("$arma_equipada") == "facao_rustico", "o facão sai e vai para a mão");
        await Tap(Key.Escape);
        await Wait(0.5);
        await Talk();
        Check(Step("s4"), "o facão fecha o s3");
        Hold(Key.Up, true);
        await Wait(0.2);
        Hold(Key.Up, false);
        await Wait(0.2);
        Check(Free(), "andar para cima ao lado do artesão não abre a janela dele");
        await Tap(Key.I);
        await Wait(0.5);
        await Shot("mochila");
        await Tap(Key.I);
        await Wait(0.3);

        // salvar e carregar no meio do caminho
        await SaveAndLoad();

        // s4: a porteira e a luta
        await GoTo(Gate);
        await Shot("porteira");
        Colors("andando, depois de carregar");
        for (int tries = 0; tries < 5 && !Flag("$teiu_limpo"); tries++)
        {
            await GoTo(Arena + new Vector2(0, 90));
            await GoTo(Arena, 4, stopOnEvent: true);
            await Until(() => !Free() || Find<EncounterWindow>() != null, "chegar ao terreiro chama a luta");
            await Talk();
            await Until(() => Find<EncounterWindow>() != null, "o aviso de risco abre");
            await Wait(0.4);
            if (tries == 0)
                await Shot("risco");
            await Tap(Key.Enter);
            await Until(() => Find<CombatWindow>() != null, "Lutar abre a luta");
            await Wait(1);
            if (tries == 0)
            {
                await Shot("luta");
                Colors("na luta", new Rect2(110, 77, 73, 73));
            }
            var fight = Find<CombatWindow>()!;
            var playing = fight.AutoPlay();
            await Wait(4);
            if (tries == 0)
                await Shot("golpe");
            await playing;
            await Wait(1.5);
            await Shot(tries == 0 ? "fim_da_luta" : "fim_da_luta_" + (tries + 1));
            await Tap(Key.Enter);
            await Until(() => Find<CombatWindow>() == null, "Continuar fecha a luta");
            await Wait(0.5);
            await Talk();
        }
        Check(Flag("$teiu_limpo"), "o teiú é limpo");
        await GoTo(new Vector2(2620, 460), 8, stopOnEvent: true);
        await Wait(0.3);
        await Shot("venceu");
        await Talk();
        Check(Step("s5"), "a vitória fecha o s4");

        // o bornal, a saída fechada e o jogo salvo
        await Interact(Bag);
        await Wait(0.5);
        await Talk();
        Check(Num("$item_gibao_de_couro") == 1, "o bornal dá o gibão");
        await Tap(Key.I);
        await Wait(0.3);
        await Tap(Key.Left);   // dá a volta: o gibão é o último da mochila
        await Tap(Key.Enter);
        await Wait(0.3);
        await Shot("gibao");
        Check(Str("$armadura_equipada") == "gibao_de_couro", "o gibão veste com as setas e Enter");
        await Tap(Key.I);
        await Wait(0.3);
        await GoTo(Exit, 4, stopOnEvent: true);
        await Wait(0.4);
        await Shot("saida");
        Check(!Free(), "a saída está na névoa e a Margarida avisa");
        await Talk();
        await SaveAndLoad();

        // o mundo vivo: de volta ao acampamento, o Mestre Nonato já sabe do teiú e o Bento fez a rota dele
        var bento = Player().GetParent().GetNode<Node2D>("bento");
        var left = bento.Position;
        await GoTo(Artisan() + new Vector2(-40, 0), 30);
        await Wait(0.6);
        await Shot("mundo_vivo");
        await Until(() => bento.Position.DistanceTo(left) > 50, "o Bento cumpre a rota dele sozinho", 45);
        await Interact(Artisan());
        await Until(() => Find<CraftingWindow>() != null, "falar com o artesão onde ele estiver abre a encomenda");
        await Wait(0.4);
        await Shot("artesao_depois");
        Check(Find<CraftingWindow>()!.Speech.Contains("teiú"), "a fala do artesão muda depois do teiú");
        await Tap(Key.Escape);
        Say($"quadro mais lento no mapa: {_slowest * 1000:0} ms");
    }

    /// <summary>Esc, Salvar no espaço 1, Voltar ao título, Continuar: o lugar, a missão e as variáveis têm de ser os mesmos.</summary>
    private async Task SaveAndLoad()
    {
        var spot = Player().Position;
        string before = Snapshot();
        await Tap(Key.Escape);
        await Wait(0.4);
        await Tap(Key.Down);
        await Tap(Key.Enter);
        await Wait(0.4);
        await Shot("salvar");
        await Tap(Key.Enter);
        await Wait(0.6);
        if (!Free())
            await Tap(Key.Escape);
        await Wait(0.3);
        _jogo.Call("titulo");
        await Until(() => Find<TitleMenu>() != null, "volta ao título");
        await Wait(0.5);
        await Shot("continuar");
        await Tap(Key.Enter);   // com jogo salvo, o foco nasce no Continuar
        await Until(() => _jogo.Call("mapa").AsString() != "" && Free(), "Continuar abre o jogo salvo");
        await Wait(0.8);
        await Shot("carregado");
        string after = Snapshot();
        Check(spot.DistanceTo(Player().Position) < 2, "carregar volta ao mesmo lugar");
        Check(before == after, before == after ? "salvar e carregar volta igual" : $"salvar e carregar volta igual\n  antes  {before}\n  depois {after}");
    }

    private string Snapshot()
    {
        string[] vars = ["$nome", "$pele", "$camisa", "$lenco", "$calca", "$item_galho", "$item_pedra", "$item_fibra", "$item_facao_rustico",
            "$item_gibao_de_couro", "$arma_equipada", "$armadura_equipada", "$vida", "$vida_max", "$teiu_limpo"];
        return $"{string.Join(",", Steps())} {string.Join(" ", vars.Select(v => v + "=" + Value(v)))}";
    }

    /// <summary>O save guarda todo número como decimal: 1 e 1.0 são o mesmo.</summary>
    private string Value(string name)
    {
        var v = _jogo.Call("variavel", name);
        return v.VariantType is Variant.Type.Int or Variant.Type.Float ? v.AsDouble().ToString() : v.ToString();
    }

    // --- o que o jogo diz ---

    private Vector2 Artisan() => Player().GetParent().GetNode<Node2D>("artesao").Position;   // ele anda
    private CharacterBody2D Player() => (CharacterBody2D)_jogo.Call("jogador").AsGodotObject();
    private bool Free() => _jogo.Call("livre").AsBool() && !GetTree().Paused;
    private double Num(string name) => _jogo.Call("variavel", name).AsDouble();
    private string Str(string name) => _jogo.Call("variavel", name).AsString();
    private bool Flag(string name) => _jogo.Call("variavel", name).AsBool();
    private T? Find<T>() where T : Node => _ui.GetChildren().OfType<T>().FirstOrDefault(n => !n.IsQueuedForDeletion());

    private string[] Steps() => [.. _jogo.Call("missoes_ativas").AsGodotArray().SelectMany(q =>
        q.AsGodotDictionary()["passos"].AsGodotArray().Select(s => s.AsGodotDictionary()["id"].AsString()))];

    private bool Step(string id) => Steps().Contains(id);

    private void Say(string line)
    {
        GD.Print("PROVA " + line);
        System.IO.File.AppendAllText(_dir + "/prova.txt", line + "\n");
    }

    private void Check(bool ok, string what)
    {
        if (!ok)
            _fails++;
        Say($"{(ok ? "ok   " : "FALHA")} {what}");
    }

    /// <summary>
    /// Na tela, o tocado tem de estar com a camisa anil da criação, e não a crua da arte. No mapa ele fica no meio da tela
    /// (a câmera segue) e a luz muda a cor: conta os pixels de azul claro (o anil da calça da arte é mais
    /// escuro).
    /// </summary>
    private void Colors(string where, Rect2? at = null)
    {
        var img = GetViewport().GetTexture().GetImage();
        float scale = img.GetWidth() / 640f;
        var part = at ?? new Rect2(300, 137, 40, 43);   // na tela de 640x360
        var r = new Rect2I((Vector2I)(part.Position * scale), (Vector2I)(part.Size * scale));
        int blue = 0;
        for (int y = r.Position.Y; y < r.End.Y; y++)
            for (int x = r.Position.X; x < r.End.X; x++)
                if (img.GetPixel(x, y) is var c && c.B > c.R + 0.15f && c.G > 0.4f)
                    blue++;
        Check(blue / (scale * scale) > 11, $"a camisa anil aparece {where} ({blue} pixels)");
    }

    // --- o que o jogador faz ---

    private async Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

    private async Task Until(Func<bool> ready, string what, double seconds = 15)
    {
        for (double t = 0; !ready(); t += 0.1)
        {
            if (t > seconds)
                throw new TimeoutException("não aconteceu: " + what);
            await Wait(0.1);
        }
        Say("ok    " + what);
    }

    private async Task Tap(Key key, char unicode = '\0')
    {
        Send(key, true, unicode);
        await Hand();
        Send(key, false);
        await Hand();
    }

    /// <summary>O tempo do dedo na tecla, sempre o real: com o jogo acelerado, um toque ainda dura alguns quadros.</summary>
    private async Task Hand() => await ToSignal(GetTree().CreateTimer(0.08, ignoreTimeScale: true), SceneTreeTimer.SignalName.Timeout);

    private static void Send(Key key, bool down, char unicode = '\0') =>
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down, Unicode = unicode });

    /// <summary>Passa a conversa com Enter até o jogador poder andar (ou uma janela do Eras abrir).</summary>
    private async Task Talk()
    {
        for (int i = 0; i < 60 && !_jogo.Call("livre").AsBool(); i++)
        {
            await Tap(Key.Enter);
            await Wait(0.15);
        }
        await Wait(0.2);
    }

    /// <summary>Anda até perto do objeto, encosta nele e aperta Enter.</summary>
    private async Task Interact(Vector2 at)
    {
        await GoTo(at, 48);
        for (int i = 0; i < 40 && Player().Position.DistanceTo(at) > 14; i++)
        {
            Steer(at - Player().Position);
            await Frame();
        }
        Steer(Vector2.Zero);
        await Wait(0.15);
        await Tap(Key.Enter);
    }

    /// <summary>Anda com as setas pelo caminho livre até ficar a <paramref name="near"/> pixels do ponto.</summary>
    private async Task GoTo(Vector2 goal, float near = 10, bool stopOnEvent = false)
    {
        var path = Route(Player().Position, goal);
        int i = 0, stuck = 0, detours = 0, frames = 0;
        var last = Player().Position;
        while (Player().Position.DistanceTo(goal) > near && i < path.Length)
        {
            if (!Free())
            {
                Steer(Vector2.Zero);
                if (stopOnEvent)
                    return;
                await Talk();
            }
            var d = path[i] - Player().Position;
            if (d.Length() < 6)
            {
                i++;
                continue;
            }
            Steer(d);
            await Frame();
            if (++frames > 20)   // os primeiros pagam a conta do caminho, que é da prova
                _slowest = Math.Max(_slowest, GetProcessDeltaTime() / Engine.TimeScale);
            stuck = Player().Position.DistanceTo(last) < 0.2f ? stuck + 1 : 0;
            last = Player().Position;
            if (stuck <= 30)
                continue;
            // raspou na quina de um objeto: volta um pouco, como faria o jogador, e refaz o caminho
            if (++detours > 4)
                throw new InvalidOperationException($"preso em {last.Round()} indo para {goal}");
            Steer(detours % 2 == 1 ? -d : d.Orthogonal());
            for (int f = 0; f < 12; f++)
                await Frame();
            path = Route(Player().Position, goal);
            (i, stuck, frames) = (0, 0, 0);
        }
        Steer(Vector2.Zero);
        await Frame();
    }

    private static void Steer(Vector2 d)
    {
        Hold(Key.Right, d.X > 2);
        Hold(Key.Left, d.X < -2);
        Hold(Key.Down, d.Y > 2);
        Hold(Key.Up, d.Y < -2);
    }

    private static void Hold(Key key, bool down)
    {
        if (Input.IsPhysicalKeyPressed(key) != down)
            Send(key, down);
        Input.FlushBufferedEvents();   // vale já no próximo passo da física
    }

    private Vector2[] Route(Vector2 from, Vector2 goal)
    {
        var player = Player();
        var shape = player.GetChildren().OfType<CollisionShape2D>().First();
        var size = new Vector2I(3200 / Cell, 1440 / Cell);
        var grid = new AStarGrid2D
        {
            Region = new Rect2I(Vector2I.Zero, size), CellSize = new Vector2(Cell, Cell), Offset = new Vector2(Cell / 2f, Cell / 2f),
            DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles
        };
        grid.Update();
        var space = player.GetWorld2D().DirectSpaceState;
        var ask = new PhysicsShapeQueryParameters2D { Shape = shape.Shape, Exclude = [player.GetRid()], Margin = 1 };
        for (int y = 0; y < size.Y; y++)
            for (int x = 0; x < size.X; x++)
            {
                var c = new Vector2I(x, y);
                ask.Transform = new Transform2D(0, grid.GetPointPosition(c) + shape.Position);
                if (space.IntersectShape(ask, 1).Count > 0)
                    grid.SetPointSolid(c);
            }
        var start = (Vector2I)(from / Cell).Floor();
        grid.SetPointSolid(start, false);
        // o destino pode ser um objeto sólido: vai até a casa livre mais perto dele
        var target = (Vector2I)(goal / Cell).Floor();
        var path = grid.GetPointPath(start, target, true);
        if (path.Length == 0)
            throw new InvalidOperationException($"sem caminho de {from.Round()} para {goal}");
        return grid.IsPointSolid(target) ? path : [.. path, goal];
    }

    private async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_dir}/{++_shots:00}_{name}.png");
    }
}

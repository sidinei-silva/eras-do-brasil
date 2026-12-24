#nullable enable
using System.Linq;
using Eras.Client.Hud;
using Eras.Client.Play;
using Godot;

namespace Eras.Client;

/// <summary>
/// Autoload do Eras: liga o código C# do jogo ao jogo da IDE (o autoload <c>Jogo</c>, em <c>ide/jogo.gd</c>).
/// O mapa, o diálogo, os eventos e o salvar são do jogo da IDE; as telas e regras do Eras (abertura, menu, combate,
/// fabricação, criação de personagem, HUD) são daqui e chamam o <c>core</c>. O título é próprio (Jogo.titulo_proprio): na primeira vez toca a
/// abertura, depois o menu.
/// Para os testes: --eras-shot=arquivo.png e --eras-shot-after=segundos tiram uma foto e fecham;
/// --eras-seek=segundos começa o vídeo da abertura dali; --eras-skip-opening vai direto ao menu;
/// --eras-new começa um jogo novo sem passar pelo menu; --eras-create=Nome,2,0,0,0 abre a criação de personagem e preenche; com --eras-new, confirma;
/// --eras-inventory abre o inventário depois dos Enter; --eras-inventory=item equipa ou tira;
/// --eras-log=texto escreve no registro; --eras-enter=n aperta Enter n vezes (passa o diálogo);
/// --eras-event=chave abre a tela do evento (artesão, coleta, luta) como se o mapa o rodasse; --eras-set=$a=1;$b=x muda variáveis;
/// --eras-at=x,y põe o jogador nesse ponto do mapa;
/// --eras-auto fabrica ou joga a luta sozinho; --eras-auto=abrir só aceita a luta e para nela;
/// --eras-auto=fim joga e para no resultado (=golpes usa também a defesa e as habilidades); --eras-prova=pasta joga a fatia inteira (Walkthrough).
/// Os mesmos argumentos podem vir na variável de ambiente ERAS_ARGS (para o Jogar da IDE).
/// </summary>
public partial class Eras : Node
{
    public Node Jogo { get; private set; } = null!;

    private CanvasLayer _ui = null!;
    private CanvasLayer _hudLayer = null!;
    private OpeningConfig _cfg = null!;
    private HudConfig _hudCfg = null!;
    private UiKit _kit = null!;
    private HudView? _hud;
    private InventoryWindow? _inventory;
    private StationsConfig _stations = null!;
    private PlayState _play = null!;
    private MapLook _look = null!;
    private Control? _modal;
    private bool _openingDone;

    /// <summary>Escreve no registro do HUD (combate, fabricação). Sem HUD, não faz nada.</summary>
    public void Log(string text) => _hud?.Log.Add(text);

    public override void _Ready()
    {
        Jogo = GetNode("/root/Jogo");
        ProcessMode = ProcessModeEnum.Always;   // as telas do Eras pausam o jogo e continuam rodando
        Jogo.Set("titulo_proprio", true);
        Jogo.Set("hud_proprio", true);
        _cfg = OpeningConfig.Load();
        _hudCfg = HudConfig.Load();
        _kit = new UiKit(Jogo);
        _stations = StationsConfig.Load();
        _play = new PlayState(Jogo, _hudCfg);
        AddChild(new Sound(Jogo));
        AddChild(_look = new MapLook(Jogo, _play, _hudCfg, _kit));
        AddChild(new MapLife(Jogo, _play, _hudCfg, _kit));
        _ui = new CanvasLayer { Layer = 50 };
        AddChild(_ui);
        // o HUD fica na camada das telas do player (1), antes delas na árvore: o diálogo e o menu cobrem o HUD
        _hudLayer = new CanvasLayer { Layer = 1 };
        AddChild(_hudLayer);
        Options.Load();
        Jogo.Connect("pronto", Callable.From(() => GD.Print("ERAS C# pronto")));
        Jogo.Connect("titulo_aberto", Callable.From(OnTitle));
        Jogo.Connect("mapa_aberto", Callable.From((string _) => ShowHud()));
        Jogo.Connect("aviso_novo", Callable.From((string texto) => Log(texto)));
        Jogo.Connect("evento", Callable.From((string chave) => OnEvent(chave)));
        _openingDone = Arg("eras-skip-opening") != null;
        if (Arg("eras-prova") is { } proof)
        {
            Engine.TimeScale = double.Parse(Arg("eras-rapido") ?? "1", System.Globalization.CultureInfo.InvariantCulture);
            AddChild(new Walkthrough(Jogo, _ui, proof));
        }
        if (Arg("eras-shot") is { } shot)
            GetTree().CreateTimer(double.Parse(Arg("eras-shot-after") ?? "3", System.Globalization.CultureInfo.InvariantCulture))
                .Timeout += () => TakeShot(shot);
    }

    private void ShowHud()
    {
        Sound.Background("asset:som_ambiente_sertao");
        if (_hud != null)
            return;
        _hud = new HudView(Jogo, _hudCfg, _kit);
        _hud.BagPressed += TryOpenInventory;
        _hudLayer.AddChild(_hud);
    }

    private void HideHud()
    {
        _hud?.QueueFree();
        _hud = null;
        _inventory?.QueueFree();
        _inventory = null;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.I } || !CanOpenInventory)
            return;
        GetViewport().SetInputAsHandled();
        OpenInventory();
    }

    private bool CanOpenInventory => _hud != null && _inventory == null && _modal == null && Jogo.Call("livre").AsBool();

    private void TryOpenInventory()
    {
        if (CanOpenInventory)
            OpenInventory();
    }

    public void OpenInventory()
    {
        Sound.Play("mochila");
        _inventory = new InventoryWindow(_play, _hudCfg, _kit);
        _inventory.TreeExited += () => _inventory = null;
        HudBehind(_inventory);
        _ui.AddChild(_inventory);
    }

    /// <summary>Um evento do mapa rodou: se for um artesão, uma coleta ou uma luta (data/stations.json), abre a tela dela.</summary>
    private void OnEvent(string key)
    {
        if (_modal != null && IsInstanceValid(_modal))
            return;
        foreach (var c in _stations.Crafting)
            if (c.Event == key)
                OpenModal(new CraftingWindow(Jogo, _play, c, _kit, _hudCfg, Log));
        foreach (var g in _stations.Gathering)
            if (key.StartsWith(g.EventPrefix))
                OpenModal(new GatherWindow(_play, g.Item, _kit, _hudCfg, Log));
        foreach (var c in _stations.Combat)
            if (c.Event == key && !Jogo.Call("variavel", c.WinVar).AsBool())
                OpenModal(new EncounterWindow(_play, c, _stations, _kit, _hudCfg, () => OpenFight(c)));
    }

    private void OpenFight(CombatStation c) => OpenModal(new CombatWindow(Jogo, _play, c, _kit, _hudCfg, Log));

    private void OpenModal(Control w)
    {
        _modal = w;
        w.TreeExited += () =>
        {
            if (_modal == w)
                _modal = null;
        };
        HudBehind(w);
        _ui.AddChild(w);
    }

    /// <summary>Um painel por vez: o HUD some enquanto a janela está aberta.</summary>
    private void HudBehind(Control window)
    {
        if (_hud == null)
            return;
        _hud.Visible = false;
        window.TreeExited += () =>
        {
            if (_hud != null && IsInstanceValid(_hud) && _modal == null)
                _hud.Visible = true;
        };
    }

    private void OnTitle()
    {
        HideHud();
        if (!_openingDone)
        {
            _openingDone = true;
            var seek = double.Parse(Arg("eras-seek") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            var opening = new OpeningScreen(_cfg, VideoFile(), seek);
            Sound.Background("");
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

    private void ShowMenu()
    {
        Sound.Background(_cfg.Music, -8);
        if (Arg("eras-create") is { } choices)
        {
            var creation = ShowCreation();
            if (choices != "")
                creation.Fill(choices);
            if (Arg("eras-new") != null)
            {
                AfterNewGame();
                creation.Confirm();
            }
            return;
        }
        if (Arg("eras-new") != null)
        {
            AfterNewGame();
            Jogo.Call("novo_jogo");
            return;
        }
        _ui.AddChild(new TitleMenu(Jogo, _cfg, Background(), () => ShowCreation()));
    }

    /// <summary>A criação de personagem; confirmada, começa o jogo e grava as escolhas nas variáveis da partida nova.</summary>
    private CharacterCreation ShowCreation()
    {
        var w = new CharacterCreation(_play.Look, _hudCfg, _kit);
        w.Cancelled += () =>
        {
            w.QueueFree();
            ShowMenu();
        };
        w.Done += (name, picks) =>
        {
            // a partida nova zera as variáveis; o mapa só avisa depois disso
            Jogo.Connect("mapa_aberto", Callable.From((string _) => _play.SetLook(name, picks)), (uint)ConnectFlags.OneShot);
            w.QueueFree();
            Jogo.Call("novo_jogo");
        };
        _ui.AddChild(w);
        return w;
    }

    /// <summary>Teste: o que os argumentos pedem depois de o mapa abrir.</summary>
    private void AfterNewGame()
    {
        Jogo.Connect("mapa_aberto", Callable.From((string _) =>
        {
            if (Arg("eras-set") is { } sets)
                foreach (var kv in sets.Split(';'))
                    if (kv.Split('=', 2) is [var k, var v])
                        Jogo.Call("mudar_variavel", k, v == "true" ? true : v == "false" ? false
                            : double.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : v);
            if (Arg("eras-at")?.Split(',') is [var ax, var ay] && Jogo.Call("jogador").AsGodotObject() is Node2D who)
                who.Position = new Vector2(ax.ToInt(), ay.ToInt());
            if (Arg("eras-log") is { } t)
                foreach (var line in t.Split('|'))
                    Log(line);
            if (int.TryParse(Arg("eras-enter") ?? "", out var presses) || Arg("eras-event") != null || Arg("eras-inventory") != null)
                PressEnter(presses, Arg("eras-event"));
        }), (uint)ConnectFlags.OneShot | (uint)ConnectFlags.Deferred);
    }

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

    /// <summary>Teste: aperta Enter n vezes, uma a cada 0,4 s (passa o diálogo); depois roda o evento, se houver.</summary>
    private async void PressEnter(int n, string? thenEvent)
    {
        for (int i = 0; i < n; i++)
        {
            await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
            foreach (var down in new[] { true, false })
                Input.ParseInputEvent(new InputEventKey { Keycode = Key.Enter, PhysicalKeycode = Key.Enter, Pressed = down });
        }
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        if (thenEvent != null)
            OnEvent(thenEvent);
        if (Arg("eras-inventory") != null && _inventory == null)
        {
            OpenInventory();
            _inventory!.Try(Arg("eras-inventory")!);
        }
        if (Arg("eras-auto") == null)
            return;
        if (_modal is CraftingWindow cw)
        {
            cw.Craft();
            GD.Print($"ERAS fabricou facao={Jogo.Call("variavel", "$item_facao_rustico")} mao={Jogo.Call("variavel", "$arma_equipada")}");
        }
        else if (_modal is EncounterWindow enc)
        {
            enc.Accept();
            await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);
            if (_modal is not CombatWindow fight)
                return;
            if (Arg("eras-auto") == "abrir")
                return;
            await fight.AutoPlay(Arg("eras-auto") == "golpes");
            if (Arg("eras-auto") is "fim" or "golpes")
                return;
            await ToSignal(GetTree().CreateTimer(2.0), SceneTreeTimer.SignalName.Timeout);
            fight.Finish();
            GD.Print($"ERAS depois teiu_limpo={Jogo.Call("variavel", "$teiu_limpo")} vida={Jogo.Call("variavel", "$vida")}");
        }
    }

    private void TakeShot(string file)
    {
        GetViewport().GetTexture().GetImage().SavePng(file);
        GD.Print("ERAS foto " + file);
        GetTree().Quit();
    }

    private static string? Arg(string name)
    {
        foreach (var a in OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).Concat(OS.GetEnvironment("ERAS_ARGS").Split(' ')))
        {
            if (a == "--" + name)
                return "";
            if (a.StartsWith("--" + name + "="))
                return a[(name.Length + 3)..];
        }
        return null;
    }
}

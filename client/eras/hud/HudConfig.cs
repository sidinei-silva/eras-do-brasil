#nullable enable
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace Eras.Client.Hud;

/// <summary>
/// O HUD (data/hud.json, embutido no assembly): as variáveis do jogo da IDE que ele lê, os itens do inventário
/// (item X → variável ItemVarPrefix+X e ícone IconPrefix+X), os
/// espaços da mochila, o corpo do personagem com as camadas de equipamento (WornPrefix+X) e as peças do kit de interface.
/// </summary>
public sealed record HudConfig(
    string Life, string LifeMax, string Dom, string DomMax, string Weapon, string Armor,
    string[] Items, string ItemVarPrefix, string IconPrefix,
    int BagSlots, string Body, string WornPrefix,
    string Bar, string Panel, int PanelMargin, string SkillSlot, string ItemSlot, string BagIcon, string DefendIcon, string QuestMark,
    int LogLines, double LogSeconds)
{
    public static HudConfig Load()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("data/hud.json")
            ?? throw new FileNotFoundException("data/hud.json não foi embutido");
        return JsonSerializer.Deserialize<HudConfig>(s) ?? throw new InvalidDataException("data/hud.json vazio");
    }
}

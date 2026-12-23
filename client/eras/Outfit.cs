#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Eras.Client;

/// <summary>
/// O que muda no corpo do jogador: as cores escolhidas na criação e as camadas de equipamento, de baixo para cima
/// (decision:equipamento_sempre_visivel).
/// </summary>
public sealed class Outfit
{
    /// <summary>O corpo como na arte, sem equipamento (os inimigos).</summary>
    public static readonly Outfit None = new([], new LookConfig("", 0, "", [], [], []), []);

    private readonly LookConfig _look;
    private readonly int[] _picks;

    public string[] Layers { get; }

    /// <summary>Igual para roupas iguais: serve de chave para guardar a folha pronta.</summary>
    public string Key { get; }

    public Outfit(string[] layers, LookConfig look, int[] picks)
    {
        Layers = layers;
        _look = look;
        _picks = picks;
        Key = string.Join("+", layers) + "|" + string.Join(",", picks);
    }

    /// <summary>Troca as cores da folha pelas da aparência. As linhas de cada troca contam dentro do quadro.</summary>
    public void Paint(Image img, bool gear, int frameHeight)
    {
        int width = img.GetWidth();
        var data = img.GetData();
        var art = (byte[])data.Clone();   // compara com a arte: uma cor já trocada pode ser a de outra regra
        bool changed = false;
        foreach (var (swap, colors) in _look.Parts.Zip(_picks).SelectMany(p => p.First.Swaps.Select(s => (s, p.First.Options[p.Second]))))
        {
            if (colors.Length == 0 || gear && !swap.OnGear)
                continue;
            var map = new Dictionary<int, int>();
            for (int i = 0; i < swap.From.Length; i++)
                map[Rgb(swap.From[i])] = Rgb(colors[swap.To[i]]);
            for (int o = 0; o < data.Length; o += 4)
            {
                int y = o / 4 / width % frameHeight;
                if (y < swap.MinY || y > swap.MaxY)
                    continue;
                if (data[o + 3] == 0 || !map.TryGetValue(art[o] << 16 | art[o + 1] << 8 | art[o + 2], out int c))
                    continue;
                (data[o], data[o + 1], data[o + 2]) = ((byte)(c >> 16), (byte)(c >> 8), (byte)c);
                changed = true;
            }
        }
        if (changed)
            img.SetData(width, img.GetHeight(), false, Image.Format.Rgba8, data);
    }

    private static int Rgb(string hex) => System.Convert.ToInt32(hex, 16);
}

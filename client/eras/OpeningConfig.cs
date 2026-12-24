#nullable enable
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace Eras.Client;

/// <summary>A abertura e o título (data/opening.json, embutido no assembly): o vídeo, onde cortar, a frase, o nome, o fundo e a música do menu.</summary>
public sealed record OpeningConfig(string Video, double CutSeconds, string WakeText, string Title, string Background, string Music)
{
    public static OpeningConfig Load()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("data/opening.json")
            ?? throw new FileNotFoundException("data/opening.json não foi embutido");
        return JsonSerializer.Deserialize<OpeningConfig>(s) ?? throw new InvalidDataException("data/opening.json vazio");
    }
}

#nullable enable
using System.Linq;

namespace Eras.Client;

/// <summary>Uma animação da folha: o primeiro quadro e quanto dura cada um, em segundos.</summary>
public sealed record Clip(int First, float[] Seconds)
{
    public float Length => Seconds.Sum();

    /// <summary>O quadro em <paramref name="time"/>; depois do fim, volta ao começo ou fica no último.</summary>
    public int At(double time, bool loop)
    {
        double t = loop ? time % Length : time;
        for (int i = 0; i < Seconds.Length - 1; i++)
        {
            if (t < Seconds[i])
                return First + i;
            t -= Seconds[i];
        }
        return First + Seconds.Length - 1;
    }
}

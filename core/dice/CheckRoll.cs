namespace Eras.Core.Dice;

/// <summary>Um teste já rolado: o natural do d20, o modificador, a Defesa ou CD e o grau. É o que a tela mostra.</summary>
public sealed record CheckRoll(int Natural, int Modifier, int Target, Degree Degree)
{
    public int Total => Natural + Modifier;

    public static (CheckRoll roll, Rng next) Roll(Rng rng, int modifier, int target)
    {
        var (natural, next) = rng.Roll(20);
        return (new CheckRoll(natural, modifier, target, Check.DegreeOf(natural, modifier, target)), next);
    }

    public string Sum => $"{Natural} {(Modifier < 0 ? "-" : "+")} {System.Math.Abs(Modifier)} = {Total}";
}

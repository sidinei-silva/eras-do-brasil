using Eras.Core.Combat;
using Eras.Core.Content;
using Eras.Core.Dice;

namespace Eras.Core.Tests;

/// <summary>Os números da fatia 1 para os testes: as regras de data/rules.json, o tocado com o facão e o teiú.</summary>
internal static class TestData
{
    public static readonly Rules Rules = Rules.FromJson(File.ReadAllText(Path.Combine(RepoRoot(), "data", "rules.json")));

    public static readonly FighterStats Tocado = new("tocado", "Tocado", 28, 10, 1, new DiceExpr(1, 6, 1), 3, 5, 1);

    public static readonly FighterStats Teiu = new("teiu_rachado", "Teiú rachado", 12, 10, 5, new DiceExpr(1, 6, 0), 2, 3, 1);

    /// <summary>A primeira semente (a partir de 1) cujo primeiro d20 é o natural pedido.</summary>
    public static ulong SeedWithFirstD20(int natural)
    {
        for (ulong s = 1; s < 100_000; s++)
            if (new Rng(s, 0).Roll(20).value == natural)
                return s;
        throw new InvalidOperationException("sem semente");
    }

    /// <summary>Luta numa grade 7×5, com o tocado e o teiú lado a lado (ou onde o teste disser).</summary>
    public static CombatState Fight(ulong seed, GridPos? player = null, GridPos? enemy = null, FighterStats? p = null,
        FighterStats? e = null) =>
        CombatRules.Start(Rules, 7, 5, p ?? Tocado, player ?? new GridPos(2, 2), e ?? Teiu, enemy ?? new GridPos(3, 2), seed);

    private static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Eras.slnx")))
            d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("Eras.slnx");
    }
}

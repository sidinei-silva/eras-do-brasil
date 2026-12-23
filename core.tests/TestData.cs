using Eras.Core.Combat;
using Eras.Core.Content;
using Eras.Core.Dice;
using Eras.Core.Items;
using Eras.Core.Skills;

namespace Eras.Core.Tests;

/// <summary>Os números da fatia 1 para os testes: as regras de data/rules.json, o tocado com o facão e o teiú.</summary>
internal static class TestData
{
    public static readonly Rules Rules = Rules.FromJson(File.ReadAllText(Path.Combine(RepoRoot(), "data", "rules.json")));

    public static readonly SkillBook Skills = SkillBook.FromJson(File.ReadAllText(Path.Combine(RepoRoot(), "data", "skills.json")));

    public static readonly Weapon FacaoDoInacio = new("facao_do_inacio", "Facão do Inácio", new DiceExpr(1, 8, 0), 1, 1, 1, 1, "inacio", 1);

    /// <summary>O tocado com a primeira arma de ancestral e as 3 habilidades dela.</summary>
    public static readonly FighterStats ComInacio = Loadout.Empty.Equip(FacaoDoInacio).ToFighter(Rules, Skills, "tocado", "Tocado");

    public static readonly FighterStats Tocado = new("tocado", "Tocado", 28, 10, 1, new DiceExpr(1, 6, 1), 3, 0, 1);

    public static readonly FighterStats Teiu = new("teiu_rachado", "Teiú rachado", 16, 10, 5, new DiceExpr(1, 6, 0), 2, 3, 1,
        Opportunity: true, Pursue: true, Curls: true, Pounce: new DiceExpr(2, 6, 2));

    /// <summary>Um inimigo de perto e um de longe sem nada de especial, para as regras de grupo.</summary>
    public static readonly FighterStats Bruto = new("bruto", "Bruto", 10, 10, 2, new DiceExpr(1, 6, 0), 2, 3, 1);
    public static readonly FighterStats Atirador = new("atirador", "Atirador", 8, 10, 2, new DiceExpr(1, 6, 0), 2, 0, 6);

    /// <summary>A primeira semente (a partir de 1) cujo primeiro d20 é o natural pedido.</summary>
    public static ulong SeedWithFirstD20(int natural)
    {
        for (ulong s = 1; s < 100_000; s++)
            if (new Rng(s, 0).Roll(20).value == natural)
                return s;
        throw new InvalidOperationException("sem semente");
    }

    /// <summary>Luta no campo do jogo; sem dizer nada, o tocado em (4,2) colado no teiú em (5,2).</summary>
    public static CombatState Fight(ulong seed, GridPos? player = null, GridPos? enemy = null, FighterStats? p = null,
        FighterStats? e = null, params GridPos[] obstacles) =>
        Group(seed, player ?? new GridPos(4, 2), p ?? Tocado, obstacles, (e ?? Teiu, enemy ?? new GridPos(5, 2)));

    public static CombatState Group(ulong seed, GridPos player, FighterStats p, GridPos[] obstacles,
        params (FighterStats stats, GridPos pos)[] enemies) =>
        CombatRules.Start(Rules, new Field(Rules.FieldWidth, Rules.FieldHeight, [.. obstacles]), p, player, enemies, seed);

    private static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Eras.slnx")))
            d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("Eras.slnx");
    }
}

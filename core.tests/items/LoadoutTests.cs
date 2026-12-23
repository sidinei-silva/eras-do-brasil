using Eras.Core.Combat;
using Eras.Core.Items;

namespace Eras.Core.Tests.Items;

public class LoadoutTests
{
    [Fact]
    public void ToFighter_ComOFacao_ForcaBrutaEntraNoAcertoENoDano()
    {
        var facao = new Weapon("facao_rustico", "Facão rústico", DiceExpr.Parse("1d6"), 1, 1, 1, 0);
        var f = Loadout.Empty.Equip(facao).ToFighter(TestData.Rules, TestData.Skills, "tocado", "Tocado");
        Assert.Equal(1, f.AttackBonus);
        Assert.Equal(new DiceExpr(1, 6, 1), f.Damage);
        Assert.Equal(28, f.MaxHp);
        Assert.Equal(10, f.Defense);
        Assert.Equal(3, f.Actions);
    }

    [Fact]
    public void ToFighter_ComOGibao_VigorAumentaAVida()
    {
        var f = Loadout.Empty.Equip(new Armor("gibao_de_couro", "Gibão de couro", 1)).ToFighter(TestData.Rules, TestData.Skills, "tocado", "Tocado");
        Assert.Equal(32, f.MaxHp);
        Assert.Equal(10, f.Defense);
        Assert.Equal(0, f.AttackBonus);
    }

    [Fact]
    public void ToFighter_SemArma_GolpeEhSoco()
    {
        var f = Loadout.Empty.ToFighter(TestData.Rules, TestData.Skills, "tocado", "Tocado");
        Assert.Equal(0, f.AttackBonus);
        Assert.Equal(new DiceExpr(1, 2, 0), f.Damage);
    }

    [Fact]
    public void ToFighter_ComAArmaDeAncestral_TrazAsHabilidadesDoTier()
    {
        var f = Loadout.Empty.Equip(TestData.FacaoDoInacio).ToFighter(TestData.Rules, TestData.Skills, "tocado", "Tocado");
        Assert.Equal(["empurrao", "contra_ataque", "golpe_certeiro"], f.Skills.Select(s => s.Id));
        Assert.Equal(2, f.AttackBonus);
        Assert.Equal(new DiceExpr(1, 8, 1), f.Damage);
    }
}

using Eras.Core.Combat;
using Eras.Core.Skills;

namespace Eras.Core.Tests.Skills;

public class SkillBookTests
{
    private static Skill Opcao(string id, int slot, int tier) => new(id, id, "x", slot, tier, 1, SkillKind.Attack, 0, new DiceExpr(1, 4, 0), 0);

    [Fact]
    public void FromJson_Inacio_Tem3HabilidadesNoTier1UmaPorEspaco() =>
        Assert.Equal([1, 2, 3], TestData.Skills.Unlocked("inacio", 1).Select(s => s.Slot));

    [Fact]
    public void Unlocked_TierMaior_AbreAOpcaoNova()
    {
        var book = new SkillBook([Opcao("nova", 1, 2), Opcao("a", 1, 1), Opcao("b", 2, 1)]);
        Assert.Equal(["a", "b"], book.Unlocked("x", 1).Select(s => s.Id));
        Assert.Equal(["a", "nova", "b"], book.Unlocked("x", 2).Select(s => s.Id));
    }

    [Fact]
    public void Default_ComDuasOpcoesNoEspaco_LevaUmaPorEspaco() =>
        Assert.Equal(["a", "b"], new SkillBook([Opcao("nova", 1, 2), Opcao("a", 1, 1), Opcao("b", 2, 1)]).Default("x", 2).Select(s => s.Id));
}

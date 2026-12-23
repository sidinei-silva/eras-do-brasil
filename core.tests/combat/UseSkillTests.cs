using Eras.Core.Combat;

namespace Eras.Core.Tests.Combat;

public class UseSkillTests
{
    private const int Empurrao = 0, ContraAtaque = 1, GolpeCerteiro = 2;

    private static readonly FighterStats Alvo = TestData.Teiu with { MaxHp = 99 };

    private static CombatState Luta(ulong seed = 1, GridPos? player = null, GridPos? enemy = null, params GridPos[] obstacles) =>
        TestData.Fight(seed, player, enemy, TestData.ComInacio, Alvo, obstacles);

    private static ulong Acerta => TestData.SeedWithFirstD20(12);

    [Fact]
    public void UseSkill_EmpurraoQueAcerta_GastaDuasAcoesEJogaDuasCasas()
    {
        var r = CombatRules.UseSkill(Luta(Acerta), Empurrao);
        Assert.Equal(1, r.State.ActionsLeft);
        Assert.Equal(1, r.State.AttacksThisTurn);
        Assert.Equal(new GridPos(7, 2), r.State.Enemies[0].Pos);
        Assert.Equal(r.Events[0].DamageDice[0] + 3, r.Events[0].Damage);
        Assert.Equal((8, "Empurrão"), (r.Events[0].DieSides, r.Events[0].Skill));
    }

    [Fact]
    public void UseSkill_EmpurraoContraPedraOuBorda_ParaAntes()
    {
        Assert.Equal(new GridPos(6, 2), CombatRules.UseSkill(Luta(Acerta, obstacles: new GridPos(7, 2)), Empurrao).State.Enemies[0].Pos);
        Assert.Equal(new GridPos(10, 2), CombatRules.UseSkill(Luta(Acerta, new GridPos(9, 2), new GridPos(10, 2)), Empurrao).State.Enemies[0].Pos);
    }

    [Fact]
    public void UseSkill_EmpurraoQueErra_NaoEmpurra() =>
        Assert.Equal(new GridPos(5, 2), CombatRules.UseSkill(Luta(TestData.SeedWithFirstD20(2)), Empurrao).State.Enemies[0].Pos);

    [Fact]
    public void UseSkill_DepoisDeUmGolpe_LevaMenos5EContaNoLimite()
    {
        var r = CombatRules.UseSkill(CombatRules.Attack(Luta()).State, Empurrao);
        Assert.Equal(-3, r.Events[0].Roll!.Modifier);
        Assert.Equal(2, r.State.AttacksThisTurn);
    }

    [Fact]
    public void UseSkill_GolpeCerteiro_SomaDoisNoAcertoEGastaOTurno()
    {
        var r = CombatRules.UseSkill(Luta(Acerta), GolpeCerteiro);
        Assert.Equal(4, r.Events[0].Roll!.Modifier);
        Assert.Equal(2, r.Events[0].DamageDice.Length);
        Assert.Equal(0, r.State.ActionsLeft);
    }

    [Fact]
    public void UseSkill_SemAcoesOuSemAlcance_Recusa()
    {
        Assert.False(CombatRules.UseSkill(CombatRules.Defend(Luta()).State, GolpeCerteiro).Ok);
        Assert.False(CombatRules.UseSkill(Luta(enemy: new GridPos(7, 2)), Empurrao).Ok);
        Assert.False(CombatRules.UseSkill(TestData.Fight(1), Empurrao).Ok);   // o facão rústico não tem habilidade
    }

    [Fact]
    public void UseSkill_ContraAtaque_FereSoOPrimeiroQueErraEAcabaNoTurnoSeguinte()
    {
        var inimigo = TestData.Bruto with { MaxHp = 99, AttackBonus = -30 };   // erra sempre
        var r = CombatRules.UseSkill(TestData.Fight(3, p: TestData.ComInacio, e: inimigo), ContraAtaque);
        Assert.Equal(0, r.State.AttacksThisTurn);
        Assert.False(CombatRules.UseSkill(r.State, ContraAtaque).Ok);
        var fim = CombatRules.EndTurn(r.State);
        var dano = Assert.Single(fim.Events, e => e.Actor == 0 && e.Damage > 0);
        Assert.InRange(dano.Damage, 1, 4);
        Assert.Null(fim.State.Player.Counter);
    }

    [Fact]
    public void UseSkill_ContraAtaqueComInimigoQueAcertaOuAtira_NaoFere()
    {
        var acerta = TestData.Bruto with { AttackBonus = 40 };
        var atira = TestData.Atirador with { AttackBonus = -30 };
        foreach (var e in new[] { acerta, atira })
        {
            var s = CombatRules.UseSkill(TestData.Fight(3, enemy: new GridPos(5, 2), p: TestData.ComInacio with { MaxHp = 99 }, e: e), ContraAtaque).State;
            Assert.DoesNotContain(CombatRules.EndTurn(s).Events, x => x.Actor == 0 && x.Damage > 0);
        }
    }
}

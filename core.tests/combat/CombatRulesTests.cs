using Eras.Core.Combat;

namespace Eras.Core.Tests.Combat;

public class CombatRulesTests
{
    [Fact]
    public void Attack_AcertoNormal_TiraODanoDaVida()
    {
        var s = TestData.Fight(TestData.SeedWithFirstD20(12));   // 12 + 1 = 13 contra 10: acerto, não crítico
        var r = CombatRules.Attack(s);
        Assert.True(r.Ok);
        Assert.Contains("d20: 12 + 1 = 13 contra Defesa 10: acerto", r.Log);
        int dano = 12 - r.State.Enemy.Hp;
        Assert.InRange(dano, 2, 7);
        Assert.Equal(2, r.State.ActionsLeft);
    }

    [Fact]
    public void Attack_Natural20_CriticoDobraOsDados()
    {
        var s = TestData.Fight(TestData.SeedWithFirstD20(20), e: TestData.Teiu with { MaxHp = 99 });
        var r = CombatRules.Attack(s);
        Assert.Contains(r.Log, l => l.EndsWith("crítico"));
        Assert.InRange(99 - r.State.Enemy.Hp, 3, 13);   // 2d6 + 1
    }

    [Fact]
    public void Attack_Natural1_Erra()
    {
        var r = CombatRules.Attack(TestData.Fight(TestData.SeedWithFirstD20(1)));
        Assert.Equal(12, r.State.Enemy.Hp);
        Assert.Contains(r.Log, l => l.Contains("erro"));
    }

    [Fact]
    public void Attack_SegundoGolpe_TemMenos5()
    {
        var s = TestData.Fight(1, e: TestData.Teiu with { MaxHp = 99 });
        var r = CombatRules.Attack(CombatRules.Attack(s).State);
        Assert.Contains(r.Log, l => l.StartsWith("d20:") && l.Contains("- 4 ="));
    }

    [Fact]
    public void Attack_TerceiroGolpe_Recusa()
    {
        var s = TestData.Fight(1, e: TestData.Teiu with { MaxHp = 99 });
        s = CombatRules.Attack(CombatRules.Attack(s).State).State;
        var r = CombatRules.Attack(s);
        Assert.False(r.Ok);
        Assert.Same(s, r.State);
    }

    [Fact]
    public void Attack_DePertoEstandoAtras_Recusa() =>
        Assert.False(CombatRules.Attack(TestData.Fight(1, player: Row.Back)).Ok);

    [Fact]
    public void Attack_DePertoInimigoSozinhoAtras_Alcanca() =>
        Assert.True(CombatRules.Attack(TestData.Fight(1, enemy: Row.Back)).Ok);

    [Theory]
    [InlineData(Row.Front, "- 1 =")]   // +1 de acerto, −2 com o inimigo na Frente
    [InlineData(Row.Back, "+ 1 =")]
    public void Attack_DeLonge_SaiDeTrasEPerdeColado(Row enemy, string mod)
    {
        var r = CombatRules.Attack(TestData.Fight(1, Row.Back, enemy, TestData.Tocado with { Reach = Reach.Ranged }));
        Assert.True(r.Ok);
        Assert.Contains(r.Log, l => l.StartsWith("d20:") && l.Contains(mod));
    }

    [Fact]
    public void Attack_VidaZero_InimigoLimpo()
    {
        var s = TestData.Fight(TestData.SeedWithFirstD20(15), e: TestData.Teiu with { MaxHp = 1 });
        var r = CombatRules.Attack(s);
        Assert.Equal(CombatOutcome.Cleansed, r.State.Outcome);
        Assert.Contains("Teiú rachado foi limpo.", r.Log);
        Assert.False(CombatRules.Attack(r.State).Ok);
    }

    [Theory]
    [InlineData(0, 3, 2)]   // leve: a 1ª é grátis, a 2ª custa 1
    [InlineData(3, 2, 1)]
    [InlineData(6, 1, 1)]   // pesada: 2 ações, e a 2ª troca já não cabe
    public void Shift_PeloPeso_CobraAcoes(int weight, int afterFirst, int afterSecond)
    {
        var a = CombatRules.Shift(TestData.Fight(1, p: TestData.Tocado with { Weight = weight })).State;
        Assert.Equal(Row.Back, a.Player.Row);
        Assert.Equal(afterFirst, a.ActionsLeft);
        Assert.Equal(afterSecond, CombatRules.Shift(a).State.ActionsLeft);
    }

    [Fact]
    public void Shift_NoTurnoSeguinte_ATrocaGratisVolta()
    {
        var s = CombatRules.EndTurn(CombatRules.Shift(TestData.Fight(1)).State).State;
        Assert.Equal(3, CombatRules.Shift(s).State.ActionsLeft);
    }

    [Fact]
    public void Defend_MordidaDepois_EnfrentaDefesaMais2()
    {
        var s = CombatRules.Defend(TestData.Fight(1)).State;
        var r = CombatRules.EndTurn(s);
        Assert.Contains(r.Log, l => l.StartsWith("d20:") && l.Contains("contra Defesa 12"));
        Assert.False(r.State.Player.Defending);   // acaba no começo do próximo turno do tocado
    }

    [Fact]
    public void NextIntent_AtrasSemAcaoDeSobra_VaiParaAFrente() =>
        Assert.Equal(Intent.Approach, TestData.Fight(1, enemy: Row.Back, e: TestData.Teiu with { Actions = 1 }).EnemyIntent);

    [Fact]
    public void NextIntent_AtrasComAcaoDeSobra_Morde() =>
        Assert.Equal(Intent.Bite, TestData.Fight(1, enemy: Row.Back).EnemyIntent);

    [Fact]
    public void NextIntent_MetadeDaVida_SeEnroscaUmaVez()
    {
        var s = TestData.Fight(1);
        s = s with { Enemy = s.Enemy with { Hp = 6 } };
        Assert.Equal(Intent.Curl, CombatRules.NextIntent(s));
        Assert.Equal(Intent.Bite, CombatRules.NextIntent(s with { Enemy = s.Enemy with { CurlUsed = true } }));
    }

    [Fact]
    public void EndTurn_IntencaoEnroscar_GanhaDefesaENaoAtaca()
    {
        var s = TestData.Fight(1);
        s = s with { Enemy = s.Enemy with { Hp = 6 }, EnemyIntent = Intent.Curl };
        var r = CombatRules.EndTurn(s);
        Assert.True(r.State.Enemy.Defending);
        Assert.Equal(28, r.State.Player.Hp);
        Assert.DoesNotContain(r.Log, l => l.EndsWith("morde."));
    }

    [Fact]
    public void EndTurn_InimigoAtras_VemParaAFrenteEMordeUmaVez()
    {
        var r = CombatRules.EndTurn(TestData.Fight(1, enemy: Row.Back));
        Assert.Equal(Row.Front, r.State.Enemy.Row);
        Assert.Contains("Teiú rachado vem para a frente.", r.Log);
        Assert.Single(r.Log, l => l == "Teiú rachado morde.");
        Assert.Equal(3, r.State.ActionsLeft);
        Assert.Equal(2, r.State.Round);
        Assert.StartsWith("Intenção:", r.Log[^1]);
    }

    [Fact]
    public void EndTurn_TocadoSemVida_Caiu()
    {
        var s = TestData.Fight(TestData.SeedWithFirstD20(15), p: TestData.Tocado with { MaxHp = 1 });
        var r = CombatRules.EndTurn(s);
        Assert.Equal(CombatOutcome.Fallen, r.State.Outcome);
        Assert.Equal("Você caiu.", r.Log[^1]);
    }

    [Fact]
    public void EndTurn_MesmaSemente_MesmaLuta()
    {
        var a = CombatRules.EndTurn(CombatRules.Attack(TestData.Fight(42)).State);
        var b = CombatRules.EndTurn(CombatRules.Attack(TestData.Fight(42)).State);
        Assert.Equal(a.Log.ToArray(), b.Log.ToArray());
        Assert.Equal(a.State, b.State);
    }
}

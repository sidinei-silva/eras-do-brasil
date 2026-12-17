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
    public void Attack_Longe_Recusa()
    {
        var r = CombatRules.Attack(TestData.Fight(1, enemy: new GridPos(5, 2)));
        Assert.False(r.Ok);
        Assert.Equal(["Longe demais para golpear."], r.Log.ToArray());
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

    [Fact]
    public void Move_DentroDoMovimento_GastaUmaAcao()
    {
        var r = CombatRules.Move(TestData.Fight(1, enemy: new GridPos(6, 4)), new GridPos(5, 4));
        Assert.True(r.Ok);
        Assert.Equal(new GridPos(5, 4), r.State.Player.Pos);
        Assert.Equal(2, r.State.ActionsLeft);
    }

    [Theory]
    [InlineData(6, 4)]   // longe demais (6 casas)
    [InlineData(3, 2)]   // a casa do inimigo
    [InlineData(7, 2)]   // fora da grade
    public void Move_CasaInvalida_Recusa(int x, int y)
    {
        var s = TestData.Fight(1, player: new GridPos(0, 0), enemy: new GridPos(3, 2));
        Assert.False(CombatRules.Move(s, new GridPos(x, y)).Ok);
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
    public void NextIntent_Longe_ChegaPerto() =>
        Assert.Equal(Intent.Approach, TestData.Fight(1, player: new GridPos(0, 0), enemy: new GridPos(6, 4)).EnemyIntent);

    [Fact]
    public void NextIntent_AlcancaNoTurno_Morde() =>
        Assert.Equal(Intent.Bite, TestData.Fight(1, player: new GridPos(1, 2), enemy: new GridPos(5, 2)).EnemyIntent);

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
    public void EndTurn_InimigoLonge_AndaEMorde()
    {
        var r = CombatRules.EndTurn(TestData.Fight(1, player: new GridPos(1, 2), enemy: new GridPos(5, 2)));
        Assert.Equal(1, r.State.Enemy.Pos.DistanceTo(r.State.Player.Pos));
        Assert.Contains("Teiú rachado chega perto.", r.Log);
        Assert.Contains("Teiú rachado morde.", r.Log);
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

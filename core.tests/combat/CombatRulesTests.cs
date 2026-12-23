using Eras.Core.Combat;
using Eras.Core.Dice;

namespace Eras.Core.Tests.Combat;

public class CombatRulesTests
{
    private static readonly FighterStats Alvo = TestData.Teiu with { MaxHp = 99 };

    [Fact]
    public void Attack_AcertoNormal_TiraODanoEMostraODado()
    {
        var r = CombatRules.Attack(TestData.Fight(TestData.SeedWithFirstD20(12)));   // 12 + 1 = 13 contra 10
        var e = Assert.Single(r.Events);
        Assert.Equal(new CheckRoll(12, 1, 10, Degree.Success), e.Roll);
        Assert.Single(e.DamageDice);
        Assert.Equal(e.DamageDice[0] + 1, e.Damage);
        Assert.Equal(16 - e.Damage, r.State.Enemies[0].Hp);
        Assert.Equal(2, r.State.ActionsLeft);
        Assert.Contains("12 + 1 = 13, acerto", e.Text);
    }

    [Fact]
    public void Attack_Natural20_CriticoDobraODanoTotal()
    {
        var r = CombatRules.Attack(TestData.Fight(TestData.SeedWithFirstD20(20), e: Alvo));
        Assert.Equal(2 * (Assert.Single(r.Events[0].DamageDice) + 1), r.Events[0].Damage);
        Assert.Equal(Degree.CritSuccess, r.Events[0].Roll!.Degree);
    }

    [Fact]
    public void Attack_SegundoGolpe_TemMenos5()
    {
        var r = CombatRules.Attack(CombatRules.Attack(TestData.Fight(1, e: Alvo)).State);
        Assert.Equal(-4, r.Events[0].Roll!.Modifier);
    }

    [Fact]
    public void Attack_TerceiroGolpe_Recusa()
    {
        var s = CombatRules.Attack(CombatRules.Attack(TestData.Fight(1, e: Alvo)).State).State;
        var r = CombatRules.Attack(s);
        Assert.False(r.Ok);
        Assert.Same(s, r.State);
    }

    [Theory]
    [InlineData(1, 5, false)]
    [InlineData(2, 6, true)]    // lança
    [InlineData(2, 7, false)]
    [InlineData(6, 8, true)]
    public void Attack_PeloAlcance_AcertaOuRecusa(int range, int enemyX, bool ok) =>
        Assert.Equal(ok || enemyX == 5, CombatRules.Attack(TestData.Fight(1, enemy: new GridPos(enemyX, 2), p: TestData.Tocado with { Range = range })).Ok);

    [Fact]
    public void Attack_TiroColado_PerdeEProvoca()
    {
        var r = CombatRules.Attack(TestData.Fight(1, p: TestData.Tocado with { Range = 6 }, e: Alvo));
        Assert.Equal(1, r.Events[0].Actor);                     // o teiú aproveita a brecha antes do tiro
        Assert.Equal(-1, r.Events[^1].Roll!.Modifier);          // +1 −2
        Assert.True(r.State.Enemies[0].ReactionUsed);
    }

    [Fact]
    public void Attack_UltimoInimigo_AcabaALuta()
    {
        var fraco = TestData.Bruto with { MaxHp = 1 };
        var s = TestData.Group(TestData.SeedWithFirstD20(15), new GridPos(4, 2), TestData.Tocado, [], (fraco, new GridPos(5, 2)), (fraco, new GridPos(3, 2)));
        var a = CombatRules.Attack(s, 0).State;
        Assert.Equal(CombatOutcome.Ongoing, a.Outcome);
        Assert.False(CombatRules.Attack(a, 0).Ok);              // quem já foi limpo não é alvo
        var b = CombatRules.Attack(TestData.Group(TestData.SeedWithFirstD20(15), new GridPos(4, 2), TestData.Tocado, [], (fraco, new GridPos(5, 2))));
        Assert.Equal(CombatOutcome.Cleansed, b.State.Outcome);
    }

    [Fact]
    public void Move_UmPasso_NaoProvoca()
    {
        var r = CombatRules.Move(TestData.Fight(1), new GridPos(4, 1));
        Assert.Equal(new GridPos(4, 1), r.State.Player.Pos);
        Assert.DoesNotContain(r.Events, e => e.Roll != null);
        Assert.Equal(2, r.State.ActionsLeft);
    }

    [Fact]
    public void Move_DuasCasasSaindoDePerto_ProvocaUmaVez()
    {
        var r = CombatRules.Move(TestData.Fight(1), new GridPos(2, 2));
        Assert.Single(r.Events, e => e.Roll != null);
        Assert.Equal(new GridPos(2, 2), r.State.Player.Pos);
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(3, 3)]
    [InlineData(6, 2)]
    public void Speed_PeloPeso_DefineAsCasas(int weight, int cells) =>
        Assert.Equal(cells, CombatRules.Speed(TestData.Rules, TestData.Tocado with { Weight = weight }));

    [Fact]
    public void Place_AntesDaPrimeiraAcao_EhDeGraca()
    {
        var s = CombatRules.Place(TestData.Fight(1, new GridPos(2, 2), new GridPos(6, 2)), new GridPos(1, 4)).State;
        Assert.Equal(new GridPos(1, 4), s.Player.Pos);
        Assert.Equal(3, s.ActionsLeft);
        Assert.False(CombatRules.Place(CombatRules.Defend(s).State, new GridPos(1, 0)).Ok);
    }

    [Fact]
    public void EndTurn_Defendendo_OInimigoEnfrentaMais2()
    {
        var r = CombatRules.EndTurn(CombatRules.Defend(TestData.Fight(1, e: TestData.Bruto)).State);
        Assert.All(r.Events.Where(e => e.Roll != null), e => Assert.Equal(12, e.Roll!.Target));
        Assert.False(r.State.Player.Defending);
    }

    [Fact]
    public void DefenseAgainst_EntreDoisInimigos_Perde2EDefenderAnula()
    {
        var s = TestData.Group(1, new GridPos(4, 2), TestData.Tocado, [], (TestData.Bruto, new GridPos(3, 2)), (TestData.Bruto, new GridPos(5, 2)));
        Assert.Equal(8, CombatRules.DefenseAgainst(s, 0, 1));
        Assert.Equal(10, CombatRules.DefenseAgainst(CombatRules.Defend(s).State, 0, 1));
    }

    [Fact]
    public void DefenseAgainst_TiroComPedraNoMeio_Ganha2SemSomarComDefender()
    {
        var s = TestData.Fight(1, new GridPos(2, 2), new GridPos(7, 2), e: TestData.Atirador, obstacles: new GridPos(4, 2));
        Assert.Equal(12, CombatRules.DefenseAgainst(s, 0, 1));
        Assert.Equal(12, CombatRules.DefenseAgainst(CombatRules.Defend(s).State, 0, 1));
    }

    [Fact]
    public void EndTurn_Bote_MarcaECaiNoTurnoSeguinte()
    {
        var s = TestData.Fight(1);
        Assert.Equal(Intent.Pounce, s.Enemies[0].Intent);
        s = CombatRules.EndTurn(s).State;
        Assert.Equal([new GridPos(4, 2), new GridPos(3, 2), new GridPos(2, 2)], s.Enemies[0].Marked.ToArray());
        Assert.Equal(28, s.Player.Hp);
        var parado = CombatRules.EndTurn(s);
        Assert.Contains(parado.Events, e => e.Text.StartsWith("O bote pega"));
        var fora = CombatRules.EndTurn(CombatRules.Move(s, new GridPos(4, 1)).State);
        Assert.Contains(fora.Events, e => e.Text.StartsWith("O bote passou"));
    }

    [Fact]
    public void EndTurn_MetadeDaVida_SeEnroscaUmaVezENaoAtaca()
    {
        var s = TestData.Fight(1);
        s = s with { Enemies = [s.Enemies[0] with { Hp = 6, Intent = Intent.Curl }] };
        var r = CombatRules.EndTurn(s).State;
        Assert.True(r.Enemies[0].Defending);
        Assert.Equal(28, r.Player.Hp);
        Assert.NotEqual(Intent.Curl, r.Enemies[0].Intent);
    }

    [Fact]
    public void EndTurn_DoisDePerto_OSegundoCerca()
    {
        var s = TestData.Group(1, new GridPos(4, 2), TestData.Tocado with { MaxHp = 99 }, [], (TestData.Bruto, new GridPos(5, 2)), (TestData.Bruto, new GridPos(5, 4)));
        Assert.Equal(Intent.Surround, s.Enemies[1].Intent);
        s = CombatRules.EndTurn(s).State;
        Assert.True(CombatRules.IsFlanked(s));
    }

    [Fact]
    public void EndTurn_AtiradorColado_DaUmPassoEAtira()
    {
        var r = CombatRules.EndTurn(TestData.Fight(1, e: TestData.Atirador));
        Assert.Equal(2, r.State.Enemies[0].Pos.DistanceTo(r.State.Player.Pos));
        Assert.Single(r.Events, e => e.Roll != null);
    }

    [Fact]
    public void EndTurn_VidaAcaba_JogadorCai()
    {
        var r = CombatRules.EndTurn(TestData.Fight(TestData.SeedWithFirstD20(18), p: TestData.Tocado with { MaxHp = 1 }, e: TestData.Bruto));
        Assert.Equal(CombatOutcome.Fallen, r.State.Outcome);
        Assert.False(CombatRules.EndTurn(r.State).Ok);
    }

    [Fact]
    public void Start_MesmaSemente_MesmaLuta()
    {
        static string Joga()
        {
            var s = TestData.Fight(77, new GridPos(2, 2), new GridPos(6, 2));
            var log = new List<string>();
            while (s.Outcome == CombatOutcome.Ongoing)
            {
                var step = Simulation.Next(s, FightPolicy.Reader);
                Assert.True(step.Ok);
                log.AddRange(step.Log);
                s = step.State;
            }
            return string.Join("\n", log);
        }
        Assert.Equal(Joga(), Joga());
    }
}

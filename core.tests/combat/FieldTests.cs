using Eras.Core.Combat;

namespace Eras.Core.Tests.Combat;

public class FieldTests
{
    private static Field Campo(params GridPos[] obstacles) => new(9, 5, [.. obstacles]);

    [Fact]
    public void Reachable_Diagonal_Vale1() =>
        Assert.Equal(2, Campo().Reachable(new GridPos(0, 0), 4, [])[new GridPos(2, 2)]);

    [Fact]
    public void Reachable_ObstaculoELutador_DaVolta()
    {
        var r = Campo(new GridPos(1, 1)).Reachable(new GridPos(0, 1), 3, [new GridPos(1, 0)]);
        Assert.False(r.ContainsKey(new GridPos(1, 1)));
        Assert.False(r.ContainsKey(new GridPos(1, 0)));
        Assert.Equal(2, r[new GridPos(2, 1)]);   // por baixo, na diagonal
    }

    [Fact]
    public void Reachable_ObstaculosEncostadosNaDiagonal_NaoPassa()
    {
        var r = Campo(new GridPos(1, 0), new GridPos(0, 1)).Reachable(new GridPos(0, 0), 8, []);
        Assert.Empty(r);
    }

    [Fact]
    public void Path_ObstaculoNaFrente_ContornaCasaPorCasa()
    {
        var path = Campo(new GridPos(1, 1)).Path(new GridPos(0, 1), new GridPos(2, 1), [new GridPos(1, 0)]);
        Assert.Equal([new GridPos(1, 2), new GridPos(2, 1)], path.ToArray());
    }

    [Fact]
    public void Path_SemSaida_Vazio() =>
        Assert.Empty(Campo(new GridPos(1, 0), new GridPos(0, 1)).Path(new GridPos(0, 0), new GridPos(3, 3), []));

    [Theory]
    [InlineData(4, 2, true)]    // no meio da linha
    [InlineData(4, 1, false)]   // ao lado da linha
    [InlineData(8, 2, false)]   // atrás do alvo
    public void HasCover_ObstaculoNaLinha_Cobre(int x, int y, bool cover) =>
        Assert.Equal(cover, Campo(new GridPos(x, y)).HasCover(new GridPos(7, 2), new GridPos(2, 2)));

    [Fact]
    public void LineToward_ForaDeLinha_Vazia()
    {
        Assert.Empty(Campo().LineToward(new GridPos(5, 2), new GridPos(3, 1), 3));
        Assert.Equal([new GridPos(4, 1), new GridPos(3, 0)], Campo().LineToward(new GridPos(5, 2), new GridPos(4, 1), 3).ToArray());
    }
}

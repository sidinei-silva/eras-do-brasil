using Eras.Core.Combat;
using Eras.Core.Content;
using Eras.Core.Items;

namespace Eras.Core.Tests.Content;

public class ContentReaderTests
{
    // o mesmo formato do fichas.json que a IDE exporta (recorte das fichas do facão e do teiú)
    private const string Fichas = @"{""item"": [{""id"": ""facao_rustico"", ""name"": ""Facão rústico"", ""fields"": {""kind"": ""weapon"", ""recipe"": [{""amount"": 2, ""item"": ""item:galho""}, {""amount"": 1, ""item"": ""item:pedra""}, {""amount"": 2, ""item"": ""item:fibra""}], ""stats"": {""alcance"": ""perto"", ""bonus_item"": 0, ""custo_golpe"": 1, ""dano"": ""1d6"", ""forca_bruta"": 1}}}, {""id"": ""gibao_de_couro"", ""name"": ""Gibão de couro"", ""fields"": {""kind"": ""armor"", ""stats"": {""vigor"": 1}}}], ""enemy"": [{""id"": ""teiu_rachado"", ""name"": ""Teiú rachado"", ""fields"": {""stats"": {""acoes"": 2, ""ataque"": 5, ""dano"": ""1d6"", ""defesa"": 10, ""hp"": 16, ""peso"": 3, ""oportunidade"": 1, ""perseguir"": 1, ""enrosca"": 1, ""bote"": ""2d6+2""}}}]}";

    [Fact]
    public void Recipe_FichaDoFacao_LeOsMateriaisSemPrefixo()
    {
        var r = new ContentReader(Fichas).Recipe("facao_rustico");
        Assert.Equal("facao_rustico", r.Result);
        Assert.Equal([new ItemStack("galho", 2), new ItemStack("pedra", 1), new ItemStack("fibra", 2)], r.Ingredients.ToArray());
    }

    [Fact]
    public void Weapon_FichaDoFacao_LeDanoEForcaBruta()
    {
        var w = new ContentReader(Fichas).Weapon("facao_rustico");
        Assert.Equal(new DiceExpr(1, 6, 0), w.Damage);
        Assert.Equal(1, w.ForcaBruta);
        Assert.Equal("Facão rústico", w.Name);
    }

    [Fact]
    public void Armor_FichaDoGibao_LeOVigor() =>
        Assert.Equal(new Armor("gibao_de_couro", "Gibão de couro", 1), new ContentReader(Fichas).Armor("gibao_de_couro"));

    [Fact]
    public void Enemy_FichaDoTeiu_LeOsNumeros()
    {
        var e = new ContentReader(Fichas).Enemy("teiu_rachado");
        Assert.Equal(TestData.Teiu, e);
    }

    [Fact]
    public void Enemy_IdQueNaoExiste_Recusa() =>
        Assert.Throws<KeyNotFoundException>(() => new ContentReader(Fichas).Enemy("onca"));
}

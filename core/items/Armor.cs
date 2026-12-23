namespace Eras.Core.Items;

/// <summary>Uma peça de armadura: só os atributos que ela dá. Armadura é neutra, não traz habilidade.</summary>
public sealed record Armor(string Id, string Name, int Vigor);

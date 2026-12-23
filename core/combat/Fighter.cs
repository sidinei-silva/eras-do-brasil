namespace Eras.Core.Combat;

/// <summary>
/// Quem está na luta agora: os números, a vida que resta, a posição, se está defendendo (Defesa + bônus até o próximo
/// turno dele) e se já se enroscou (o teiú só se enrosca uma vez).
/// </summary>
public sealed record Fighter(FighterStats Stats, int Hp, Row Row, bool Defending = false, bool CurlUsed = false)
{
    public static Fighter Fresh(FighterStats s, Row row) => new(s, s.MaxHp, row);
}

namespace Eras.Core.Combat;

/// <summary>
/// Quem está na luta agora: os números, a vida que resta, a casa, se está defendendo (Defesa + bônus até o próximo
/// turno dele) e se já se enroscou (o teiú só se enrosca uma vez).
/// </summary>
public sealed record Fighter(FighterStats Stats, int Hp, GridPos Pos, bool Defending = false, bool CurlUsed = false)
{
    public static Fighter Fresh(FighterStats s, GridPos pos) => new(s, s.MaxHp, pos);
}

using System.Collections.Immutable;
using Eras.Core.Skills;

namespace Eras.Core.Combat;

/// <summary>
/// Quem está na luta agora: os números, a vida que resta, a casa, se está defendendo (até o próximo turno dele), se já
/// gastou a reação da rodada, o contra-ataque que preparou e, no inimigo, a intenção e as casas que ele marcou.
/// </summary>
public sealed record Fighter(FighterStats Stats, int Hp, GridPos Pos, bool Defending = false, bool ReactionUsed = false,
    bool CurlUsed = false, Intent Intent = Intent.Approach, bool PouncedLast = false, ImmutableArray<GridPos> Marked = default,
    Skill? Counter = null)
{
    public static Fighter Fresh(FighterStats s, GridPos pos) => new(s, s.MaxHp, pos, Marked: []);

    public bool Up => Hp > 0;
}

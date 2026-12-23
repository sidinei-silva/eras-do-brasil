namespace Eras.Core.Skills;

/// <summary>Como a habilidade age na luta.</summary>
public enum SkillKind
{
    /// <summary>É um golpe: d20 contra a Defesa, conta no limite de golpes do turno e soma a Força Bruta no dano.</summary>
    Attack,
    /// <summary>Prepara a reação: o 1º golpe de perto que errar, até o próximo turno, leva o dano. Não é golpe.</summary>
    Counter
}

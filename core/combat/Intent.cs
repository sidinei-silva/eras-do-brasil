namespace Eras.Core.Combat;

/// <summary>O que o inimigo vai fazer no turno dele. Aparece antes, e cada uma pede uma resposta diferente.</summary>
public enum Intent
{
    /// <summary>Chega e golpeia: defender.</summary>
    Strike,
    /// <summary>Vai para o lado oposto de outro inimigo: sair do meio.</summary>
    Surround,
    /// <summary>Atira de longe: buscar cobertura ou colar nele.</summary>
    Shoot,
    /// <summary>Marca uma linha, que cai no turno seguinte: sair da linha.</summary>
    Pounce,
    /// <summary>Se fecha e não ataca: golpear ou se arrumar.</summary>
    Curl,
    /// <summary>Ainda não alcança: só anda.</summary>
    Approach
}

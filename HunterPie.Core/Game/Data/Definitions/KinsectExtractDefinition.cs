using HunterPie.Core.Game.Enums;

namespace HunterPie.Core.Game.Data.Definitions;

/// <summary>
/// Monster parts that give each Kinsect extract, empty when the monster does not have that extract
/// </summary>
public record KinsectExtractDefinition(
    int Id,
    string Attack,
    string Speed,
    string Defense,
    string Heal
)
{
    public string GetParts(KinsectBuff buff) => buff switch
    {
        KinsectBuff.Attack => Attack,
        KinsectBuff.Speed => Speed,
        KinsectBuff.Defense => Defense,
        KinsectBuff.Heal => Heal,
        _ => string.Empty
    };
}

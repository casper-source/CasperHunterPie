using HunterPie.Core.Client;
using HunterPie.Core.Game.Data.Definitions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace HunterPie.Core.Game.Data.Repository;

#nullable enable
public static class KinsectExtractRepository
{
    private const string WORLD_EXTRACTS_FILE = "Game/World/Data/KinsectExtractData.xml";

    private static readonly Lazy<Dictionary<int, KinsectExtractDefinition>> WorldExtracts = new(() => Load(WORLD_EXTRACTS_FILE));

    /// <summary>
    /// Finds the Kinsect extracts of a Monster Hunter: World monster
    /// </summary>
    /// <param name="monsterId">Id of the monster</param>
    /// <returns>The extracts, or null if they are not known</returns>
    public static KinsectExtractDefinition? FindBy(int monsterId) =>
        WorldExtracts.Value.GetValueOrDefault(monsterId);

    private static Dictionary<int, KinsectExtractDefinition> Load(string file)
    {
        var document = new XmlDocument();
        document.Load(ClientInfo.GetPathFor(file));

        return document.SelectNodes("//KinsectExtracts/Monster")!
            .Cast<XmlElement>()
            .Select(it => new KinsectExtractDefinition(
                Id: int.Parse(it.GetAttribute("Id")),
                Attack: it.GetAttribute("Attack"),
                Speed: it.GetAttribute("Speed"),
                Defense: it.GetAttribute("Defense"),
                Heal: it.GetAttribute("Heal")
            ))
            .ToDictionary(it => it.Id);
    }
}

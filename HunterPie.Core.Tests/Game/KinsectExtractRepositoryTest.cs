using HunterPie.Core.Client;
using HunterPie.Core.Game.Data.Definitions;
using HunterPie.Core.Game.Data.Repository;
using HunterPie.Core.Game.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Xml;

namespace HunterPie.Core.Tests.Game;

[TestClass]
public class KinsectExtractRepositoryTest
{
    private const int TRAINING_DUMMY = 98;

    [TestMethod]
    public void EveryLargeMonster_ShouldHaveTheThreeBuffExtracts()
    {
        var monsters = new XmlDocument();
        monsters.Load(ClientInfo.GetPathFor("Game/World/Data/MonsterData.xml"));

        int[] ids = monsters.SelectNodes("//GameData/Monsters/Monster")!
            .Cast<XmlElement>()
            .Select(it => int.Parse(it.GetAttribute("Id")))
            .Where(it => it != TRAINING_DUMMY)
            .ToArray();

        Assert.AreNotEqual(0, ids.Length);

        foreach (int id in ids)
        {
            KinsectExtractDefinition? extracts = KinsectExtractRepository.FindBy(id);

            Assert.IsNotNull(extracts, $"Monster {id} has no extracts");
            Assert.AreNotEqual(string.Empty, extracts.GetParts(KinsectBuff.Attack), $"Monster {id}");
            Assert.AreNotEqual(string.Empty, extracts.GetParts(KinsectBuff.Speed), $"Monster {id}");
            Assert.AreNotEqual(string.Empty, extracts.GetParts(KinsectBuff.Defense), $"Monster {id}");
        }
    }

    [TestMethod]
    public void FindBy_ShouldReturnParts()
    {
        KinsectExtractDefinition anjanath = KinsectExtractRepository.FindBy(0)!;
        KinsectExtractDefinition rathalos = KinsectExtractRepository.FindBy(1)!;

        Assert.AreEqual("Head", anjanath.GetParts(KinsectBuff.Attack));
        Assert.AreEqual("Legs", anjanath.GetParts(KinsectBuff.Speed));
        Assert.AreEqual("Body, Tail", anjanath.GetParts(KinsectBuff.Defense));
        Assert.AreEqual(string.Empty, anjanath.GetParts(KinsectBuff.Heal));

        Assert.AreEqual("Wings", rathalos.GetParts(KinsectBuff.Speed));
        Assert.AreEqual("Body, Legs", rathalos.GetParts(KinsectBuff.Defense));
        Assert.AreEqual("Tail", rathalos.GetParts(KinsectBuff.Heal));
    }

    [TestMethod]
    public void FindBy_UnknownMonster_ShouldReturnNull() =>
        Assert.IsNull(KinsectExtractRepository.FindBy(TRAINING_DUMMY));
}

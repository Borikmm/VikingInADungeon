#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static string Layout()
        {
            var cells = ((IDictionary)Read(Model, "NumberDictMapCells")).Values.Cast<object>();
            string PrintCell(object c)
            {
                var pickup = Read(c, "Pickup");
                return $"{Read(c, "Number")}/{Read(c, "IsAbyss")}/{Read(c, "IsRock")}/" +
                    $"{(pickup != null ? Read(pickup, "Kind") : null)}/{Read(c, "Fixture")}";
            }
            return string.Join(";", cells.Select(PrintCell)) + "@" + Read(Model, "StairPosition") + "@" +
                string.Join(",", Enemies.Cast<Component>().Select(foe =>
                    $"{foe.GetType().Name}/{Read(foe, "XP")}/{Read(Cell(foe), "Number")}/{Read(foe, "IsRare")}"));
        }

        private static IEnumerator ReopenTurn(bool sudden = false)
        {
            if (sudden)
            {
                yield return null;
                // Simulate closing the game without running the pause menu or OnApplicationQuit.
                GameType("BootStrap").GetMethod("LoadScene").Invoke(null, new object[] { 0 });
            }
            else
            {
                Call(Find("MSManager"), "ExitInMenu");
            }
            yield return Loaded("Menu");
            // Discard the in-memory pack. Re-read gameInfo.json through the real migration path.
            var fresh = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(fresh, "Init");
            GameType("BootStrap").GetField("GameInfoManager").SetValue(null, fresh);
            Assert.IsTrue((bool)Read(ExpeditionState(), "InProgress"));
            // A full browser restart has no prefab cache from the previous scene.
            ((IDictionary)GameType("EntitysHolder").GetField("BaseEntities").GetValue(null)).Clear();
            Click("Canvas/Buttons/Start");
            if (CanPress("ResumeRun")) Click("ResumeRun");
            yield return Loaded("SampleScene");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator LegacyOpeningCardsResumeTheBoardWithoutAnotherChoice()
        {
            yield return LoadAtHall(21);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            yield return null;
            var expected = Layout();
            var hp = Read(Hero, "XP");
            var snapshot = (string)Read(ExpeditionState(), "Checkpoint");
            StringAssert.Contains("\"Cleared\":false", snapshot);
            StringAssert.Contains("\"Choosing\":false", snapshot);
            var pack = JsonUtility.ToJson(Read(ProfileForParty(), "Pack"));
            pack = pack.Replace("\\\"Choosing\\\":false", "\\\"Choosing\\\":true")
                .Replace("\"Journey\":{", "\"Journey\":{\"DraftStep\":5,");
            StringAssert.Contains("\\\"Choosing\\\":true", pack);
            Call(ProfileForParty(), "ChangeProperty", "pack", pack);
            yield return ReopenTurn(true);
            yield return Ready();
            Assert.AreEqual(21, JourneyValue("CurrentFloor"));
            Assert.AreEqual(hp, Read(Hero, "XP"));
            Assert.AreEqual(expected, Layout());
            Assert.AreEqual(3, Read(Read(Hero, "Build"), "DamageUpgrades"));
            Assert.AreEqual("Guardian", Read(Read(Hero, "Build"), "Path").ToString());
            Assert.IsFalse((bool)Read(Find("MSManager"), "_choosing"));
            var stats = Read(Read(ProfileForParty(), "Pack"), "Stats");
            Assert.AreEqual(1L, Read(stats, "Vikings"));
            Assert.AreEqual(1L, ((long[])Read(stats, "Paths"))[2]);
            Assert.AreEqual(0L, Read(stats, "Rewards"));
        }

        [UnityTest]
        public IEnumerator ResumeFirstFloorDoesNotHealOrRepeatRecord()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""newGame"":false,""guide.SkipBasics"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Damage(Hero, 2);
            yield return new WaitForSeconds(.3f);
            var expected = Read(Hero, "XP");
            var layout = Layout();
            yield return ReopenTurn();
            Assert.AreEqual(1, JourneyValue("CurrentFloor"));
            Assert.AreEqual(expected, Read(Hero, "XP"));
            Assert.AreEqual(layout, Layout());
            Assert.AreEqual(0, Read(ExpeditionState(), "BestFloor"));
            Damage(Enemies[0], 999);
            yield return ReadDiscoveries();
            yield return Until(() => (int)Read(ExpeditionState(), "BestFloor") == 1, "record for floor 1");
            var gold = ExpeditionValue("Gold");
            yield return ReopenTurn();
            Assert.IsEmpty(Enemies);
            Assert.IsTrue(Find("Stair"));
            Assert.AreEqual(1, Read(Read(ExpeditionState(), "Income"), "Record"));
            Assert.AreEqual(gold, ExpeditionValue("Gold"));
        }

        [UnityTest]
        public IEnumerator AutosaveRestoresUnselectedCardsAndCreditsOnlyClearedFloor()
        {
            yield return LoadAtHall(25);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            // The player has one empty heart when the deck is created and heals it before reloading.
            var build = Read(Hero, "Build");
            Damage(Hero, 1 + (int)Read(build, "Ward") + (int)Read(build, "BlockPower"));
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual((int)Read(Hero, "MaxHealth") - 1, Read(Hero, "XP"));
            string[] Offers() => RewardButtons().Select(button => (string)Read(RewardOf(button), "Id")).ToArray();
            string[] expected;
            var hook = GameType("YandexGameBridge").GetField("TestVideo",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            hook.SetValue(null, (System.Action<System.Action<bool>>)(callback => callback(true)));
            try
            {
                yield return OpenRewardChoice();
                expected = Offers();
                Assert.IsNotEmpty(expected);
                Click("HealAd");
                Assert.AreEqual(Read(Hero, "MaxHealth"), Read(Hero, "XP"));
            }
            finally
            {
                hook.SetValue(null, null);
            }
            var gold = ExpeditionValue("Gold");
            yield return ReopenTurn(true);
            yield return Until(() => CanPress("InspectBoard"), "resume existing choice");
            var panel = Read(Find("MSManager"), "rewardsManager");
            Assert.AreEqual(true, Read(panel, "WoundedAtRoll"));
            Assert.AreEqual(true, Read(panel, "HealUsed"));
            Assert.AreEqual(Read(Hero, "MaxHealth"), Read(Hero, "XP"));
            CollectionAssert.AreEqual(expected, Offers());
            Assert.AreEqual(50, Read(Read(ExpeditionState(), "Income"), "Record"));
            Assert.AreEqual(gold, ExpeditionValue("Gold"));
            RewardButtons()[0].onClick.Invoke();
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 26, "selected card descends");
            yield return Ready();
            var layout = Layout();
            yield return ReopenTurn(true);
            Assert.AreEqual(26, JourneyValue("CurrentFloor"));
            Assert.AreEqual(25, Read(ExpeditionState(), "BestFloor"));
            Assert.AreEqual(layout, Layout());
        }

        [UnityTest]
        public IEnumerator ResumeSameLayoutWithAssignedTalentsWardAndPotion()
        {
            yield return LoadAtHall(27);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            var build = Read(Hero, "Build");
            Damage(Hero, 5);
            yield return new WaitForSeconds(.4f);
            Call(build, "AddArmor", 1);
            Call(build, "Empower", 2, 3);
            var feat = System.Enum.Parse(GameType("Feat"), "Roll");
            var skills = Read(build, "Skills");
            Call(skills, "Learn", feat);
            Call(skills, "Spend", feat);
            Call(Hero, "RefreshStatus");
            yield return new WaitForSeconds(1f);
            var remaining = Call(skills, "Remaining", feat);
            var layout = Layout();
            var hp = Read(Hero, "XP");
            var ward = Read(build, "Ward");
            var power = Read(build, "ArmorPoints");
            var position = Read(Cell(Hero), "Number");
            yield return Snapshot("before-resume");
            yield return ReopenTurn();
            yield return Snapshot("after-resume");
            Assert.AreEqual(27, JourneyValue("CurrentFloor"));
            Assert.AreEqual(layout, Layout());
            Assert.AreEqual(position, Read(Cell(Hero), "Number"));
            Assert.AreEqual(hp, Read(Hero, "XP"));
            var loaded = Read(Hero, "Build");
            Assert.AreEqual(ward, Read(loaded, "Ward"));
            Assert.AreEqual(power, Read(loaded, "ArmorPoints"));
            Assert.AreEqual(remaining, Call(Read(loaded, "Skills"), "Remaining", feat));
            Assert.AreEqual(2, Read(loaded, "EmpoweredTurns"));
            Assert.AreEqual(3, Read(loaded, "ExtraDamage"));
            Assert.AreEqual(2, Read(loaded, "SupportRank"));
            Assert.AreEqual(0, Read(ExpeditionState(), "BestFloor"));
        }

        [UnityTest]
        public IEnumerator BossResumesInsideTankPhaseWithSpentShield()
        {
            yield return LoadAtHall(50);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Damage(Enemies[0], 35);
            yield return new WaitForSeconds(.5f);
            Damage(Enemies[0], 1);
            yield return new WaitForSeconds(.4f);
            var tank = Find("TankStage");
            var armor = Read(tank, "_armorRemain");
            Assert.AreEqual(3, armor);
            var hp = Read(Enemies[0], "XP");
            yield return ReopenTurn();
            Assert.AreEqual(hp, Read(Enemies[0], "XP"));
            Assert.AreEqual(armor, Read(Find("TankStage"), "_armorRemain"));
            Damage(Enemies[0], 1);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(2, Read(Find("TankStage"), "_armorRemain"));
            Assert.AreEqual(hp, Read(Enemies[0], "XP"));
        }
    }
}
#endif

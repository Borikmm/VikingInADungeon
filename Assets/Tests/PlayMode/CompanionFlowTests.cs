#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static object TeamValue(string key) =>
            GameType("Fellowship").GetProperty(key, BindingFlags.Static | BindingFlags.Public |
                BindingFlags.NonPublic).GetValue(null);

        private static void StartPartyFloor(int floor)
        {
            // Use an open board and inject a single, deterministic encounter before Start.
            GameType("Allies").GetMethod("Enter").Invoke(null, new object[] { Map, floor, true });
        }

        private static IEnumerator PartyBoard()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.IsNull(Find("Allies"));
            GameType("Campaign").GetMethod("Unlock").Invoke(null, null);
        }

        private static bool WaitingForRescue =>
            (bool)GameType("Allies").GetProperty("ExitLocked").GetValue(null);

        private static IEnumerator Meet(int id)
        {
            StartPartyFloor(25);
            var controller = Map.GetComponent(GameType("Allies"));
            Assert.IsTrue((bool)Call(controller, "Encounter", id));
            yield return null;
            Assert.IsNotNull(GameObject.Find("FieldReport"));
            if (id > 0)
            {
                Assert.IsTrue((bool)Call(ProfileForParty(), "HasSpecial", id == 1 ? "hound" : "roger"));
            }
            yield return Snapshot("party-floor-" + id);
        }

        private static IEnumerator FinishConversation(int id)
        {
            var stranger = Find("AllyUnit");
            Assert.IsNotNull(stranger);
            Assert.IsTrue(WaitingForRescue);
            foreach (var target in Enemies.Cast<Component>().ToArray())
            {
                Damage(target, 500);
            }
            yield return ReadDiscoveries();
            yield return null;
            Assert.IsTrue(WaitingForRescue);
            Assert.IsNull(Find("Stair"));
            var nextCell = LandscapeCells().Where(c => (bool)Read(c, "CanHeroEnter") &&
                HexDistance(c, Cell(stranger)) == 1).OrderBy(c => HexDistance(c, Cell(Hero))).First();
            Call(Map, "MoveToCell", Cell(Hero), nextCell, Hero.gameObject);
            Call(Presenter, "ChangePlayerPos", ((int)Read(nextCell, "X"), (int)Read(nextCell, "Y")));
            yield return Until(() => CanPress("ContinueDialogue"), "walking up to the companion");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            var pointer = new PointerEventData(EventSystem.current);
            var modal = GameObject.Find("Recruitment");
            var button = GameObject.Find("ContinueDialogue");
            ExecuteEvents.ExecuteHierarchy(button, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(modal, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(modal, pointer, ExecuteEvents.pointerClickHandler);
            Assert.IsTrue(modal.activeSelf);
            yield return Snapshot("party-dialogue-" + id);
            for (int line = 0; line < 6 && CanPress("ContinueDialogue"); line++)
            {
                Click("ContinueDialogue");
                yield return null;
            }
            yield return ReadDiscoveries();
            Assert.IsFalse(WaitingForRescue);
            Assert.IsNotNull(Find("Stair"));
            Assert.IsTrue((bool)GameType("Fellowship").GetMethod("Recruited").Invoke(null, new object[] { id }));
        }

        private static object ProfileForParty() => GameType("BootStrap").GetField("GameInfoManager").GetValue(null);

        [UnityTest]
        public IEnumerator PartyBookDisclosesOnlySeenSpecialsAndResetsWithRegularEntries()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var profile = ProfileForParty();
            foreach (string key in new[] { "hound", "roger", "frost", "fire", "rare.warrior" })
            {
                Call(profile, "RecordSpecial", key);
            }
            var restored = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(restored, "Init");
            Assert.AreEqual(true, Call(restored, "HasSpecial", "fire"));
            Assert.AreEqual(false, Call(restored, "HasSpecial", "rare.brute"));
            Click("Canvas/Buttons/Almanac");
            foreach (string key in new[] { "frost", "fire" })
            {
                Assert.IsTrue(GameObject.Find(Book + "Entry-" + key + "/Portrait"));
                Click(Book + "Entry-" + key);
                yield return Snapshot("party-book-" + key);
            }
            Click(Book + "SpecialEntries");
            Assert.AreEqual("Встречено 3/8",
                Read(GameObject.Find(Book + "Special/Count").GetComponent("TextMeshProUGUI"), "text"));
            Assert.IsTrue(GameObject.Find(Book + "Special/Entry-rare.brute/Art/Unknown"));
            Assert.IsFalse(GameObject.Find(Book + "Special/Entry-hound/Art/Unknown"));
            yield return Snapshot("party-book");
            Click(Book + "Special/Entry-rare.warrior");
            yield return Snapshot("party-book-rare");
            Click(Book + "Special/Entry-rare.brute");
            yield return Snapshot("party-book-hidden");
            Click(Book + "SpecialEntries");
            Assert.IsTrue(CanPress(Book + "Entry-warrior"));
            Click(Book + "Back");
            Call(profile, "ResetTutorial");
            Assert.AreEqual(false, Call(profile, "HasSpecial", "hound"));
        }

        [UnityTest]
        public IEnumerator PartyVikingFightsSurroundingMeleeGuardsAndWaitsForConversation()
        {
            yield return PartyBoard();
            yield return Meet(0);
            var ally = Find("AllyUnit");
            var guards = Enemies.Cast<Component>().Skip(1).ToArray();
            Assert.AreEqual(4, guards.Length);
            foreach (var enemy in guards)
            {
                CollectionAssert.Contains(new[] { "Warrior", "Assassin", "TankSkeleton" }, enemy.GetType().Name);
                Assert.AreEqual(1, HexDistance(Cell(enemy), Cell(ally)));
            }
            int before = guards.Sum(enemy => (int)Read(enemy, "XP"));
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            Assert.Less(guards.Sum(enemy => (int)Read(enemy, "XP")), before);
            Assert.Less((int)Read(ally, "XP"), 8);
            for (int i = 0; i < 4 && (bool)Read(ally, "IsAlife"); i++)
            {
                var attacker = guards.FirstOrDefault(e => (bool)Read(e, "IsAlife"));
                if (!attacker) break;
                yield return AwaitBoss(Call(ally, "TakeAttackAsync", attacker));
            }
            Assert.IsFalse((bool)Read(ally, "IsAlife"));
            Assert.IsTrue(ally.transform.Find("Stunned").gameObject.activeSelf);
            yield return Snapshot("party-stunned");
            yield return FinishConversation(0);
        }

        [UnityTest]
        public IEnumerator PartyDogPreviewsItsFixedLaneAndSplashThenArcherJoins()
        {
            yield return PartyBoard();
            yield return Meet(1);
            var dog = Find("ChainHound");
            var archer = Find("AllyUnit");
            Assert.AreEqual(50, Read(dog, "XP"));
            Assert.AreEqual(false, Read(archer, "IsAlife"));
            Assert.AreEqual(1, HexDistance(Cell(dog), Cell(archer)));
            Click("FieldReport");
            yield return Until(() => CanPress("CloseFieldReport"), "hound warning");
            yield return Snapshot("party-hound-help");
            Click("CloseFieldReport");
            yield return Until(() => !GameObject.Find("FieldDetails"), "report closed");
            var near = LandscapeCells().First(c => HexDistance(Cell(Hero), c) == 3 && (bool)Read(c, "CanEnemyEnter"));
            Call(Map, "MoveToCell", Cell(dog), near, dog.gameObject);
            int hp = (int)Read(Hero, "XP");
            yield return AwaitBoss(Call(dog, "Action"));
            Assert.IsTrue((bool)Read(dog, "IsCharging"));
            Assert.AreEqual(hp, Read(Hero, "XP"));
            Assert.AreEqual(20, Call(dog, "Threat", Cell(Hero)));
            Assert.IsTrue(LandscapeCells().Any(c => HexDistance(Cell(Hero), c) == 1 &&
                (int)Call(dog, "Threat", c) == 10));
            Tap(Cell(Hero));
            yield return new WaitForSeconds(.4f);
            yield return Snapshot("party-hound-lane");
            var status = archer.transform.Find("Companion state").GetComponent<MeshRenderer>();
            Assert.IsTrue(status.enabled && status.sortingOrder > 65);
            Assert.Greater(archer.transform.Find("Companion state").GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
            Call(Presenter, "ClearPlayerMove");
            var safe = LandscapeCells().First(c => HexDistance(Cell(Hero), c) == 2 &&
                (int)Call(dog, "Threat", c) == 0 && (bool)Read(c, "CanHeroEnter"));
            Call(Map, "MoveToCell", Cell(Hero), safe, Hero.gameObject);
            Call(Presenter, "ChangePlayerPos", ((int)Read(safe, "X"), (int)Read(safe, "Y")));
            yield return AwaitBoss(Call(dog, "Action"));
            Assert.IsFalse((bool)Read(dog, "IsCharging"));
            Assert.AreEqual(hp, Read(Hero, "XP"));
            yield return FinishConversation(1);
        }

        [UnityTest]
        public IEnumerator PartyRogerFightsWithoutBoneAndJoinsWithBoneThenCanBeCalledEachFloor()
        {
            yield return PartyBoard();
            yield return Meet(2);
            var roger = Find("HostileRoger");
            Assert.IsNotNull(roger);
            Assert.IsFalse(WaitingForRescue);
            Assert.AreEqual("Companions2", roger.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite.name);
            Damage(roger, 500);
            yield return ReadDiscoveries();
            var team = TeamValue("Team");
            team.GetType().GetField("Bone").SetValue(team, true);
            StartPartyFloor(51);
            var controller = GameType("Allies").GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            Assert.IsTrue((bool)Call(controller, "Encounter", 2));
            yield return null;
            yield return FinishConversation(2);
            Assert.AreEqual(false, TeamValue("HasBone"));
            GameType("Fellowship").GetMethod("Select").Invoke(null, new object[] { 2 });
            GameType("Fellowship").GetMethod("TrainRoger").Invoke(null, null);
            yield return DescendWithoutCards();
            Click("CallAlly");
            var ally = Find("AllyUnit");
            Assert.AreEqual(2, Read(ally, "XP"));
            Assert.That(HexDistance(Cell(Hero), Cell(ally)), Is.InRange(1, 2));
            yield return null;
            Assert.IsFalse(CanPress("CallAlly"));
            Assert.AreEqual(3, TeamValue("ReadyFloor"));
            yield return Snapshot("party-summon");
            yield return ClearWave();
            yield return DescendWithoutCards();
            yield return Until(() => CanPress("CallAlly"), "Roger can join again");
            Click("CallAlly");
            Assert.IsNotNull(Find("AllyUnit"));
        }

        [UnityTest]
        public IEnumerator PartyRareWarriorThrowsBoneOnceAndAwardsStoneOnlyOnce()
        {
            yield return PartyBoard();
            var state = ExpeditionState();
            state.GetType().GetField("HighestBoss").SetValue(state, 20);
            StartPartyFloor(21);
            var book = GameType("DataBook");
            var values = (IDictionary)book.GetField("_data", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            try
            {
                values["rare.chance"] = "100";
                values["rare.stoneChance"] = "100";
                Call(Map, "SpawnEnemys", 1, Enum.Parse(GameType("EnemyType"), "warrior"), 1);
                var warrior = (Component)Enemies[1];
                var start = LandscapeCells().First(c => HexDistance(c, Cell(Hero)) == 3 &&
                    (bool)Read(c, "CanEnemyEnter"));
                Call(Map, "MoveToCell", Cell(warrior), start, warrior.gameObject);
                yield return null;
                Assert.AreEqual(true, Read(warrior, "IsRare"));
                Assert.AreEqual(true, Call(ProfileForParty(), "HasSpecial", "rare.warrior"));
                Assert.AreEqual(3, Read(warrior, "XP"));
                Assert.IsTrue(warrior.transform.Find("Rare").gameObject.activeSelf);
                yield return Snapshot("party-rare");
                int hp = (int)Read(Hero, "XP");
                yield return AwaitBoss(Call(warrior, "Action"));
                Assert.AreEqual(hp - 1, Read(Hero, "XP"));
                Assert.AreSame(start, Cell(warrior));
                yield return AwaitBoss(Call(warrior, "Action"));
                Assert.AreNotSame(start, Cell(warrior));
                Assert.AreEqual(hp - 1, Read(Hero, "XP"));
                int coins = (int)ExpeditionValue("Gold");
                int stones = (int)TeamValue("Stones");
                Damage(warrior, 500);
                Damage(warrior, 500);
                Assert.AreEqual(stones + 1, TeamValue("Stones"));
                Assert.AreEqual(coins + 4, ExpeditionValue("Gold"), "Double gold for one rare warrior");
            }
            finally
            {
                book.GetMethod("Reload").Invoke(null, null);
            }
        }
    }
}
#endif

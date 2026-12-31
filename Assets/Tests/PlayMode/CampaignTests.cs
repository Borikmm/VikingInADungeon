#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static void Damage(object target, int amount)
        {
            target.GetType().GetMethod("GetDamage", new[] { typeof(int) }).Invoke(target, new object[] { amount });
        }

        [UnityTest]
        public IEnumerator BerserkerTakesDoubleDamageAndHealsTwoHeartsForOneDoubleKill()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            var bus = GameType("BootStrap").GetField("EventBus").GetValue(null);
            var next = GameType("NextLevel");
            bus.GetType().GetMethod("Raise").MakeGenericMethod(next)
                .Invoke(bus, new[] { System.Activator.CreateInstance(next) });
            yield return Ready();
            Assert.AreEqual(2, Enemies.Count);
            Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), "Berserker"));
            Assert.AreEqual(6, Read(Hero, "XP"));
            for (int i = 0; i < 2; i++)
            {
                var enemy = (Component)Enemies[i];
                var destination = Call(Map, "GetCellWithXY", 2 + i * 2, 0);
                Call(Map, "MoveToCell", Cell(enemy), destination, enemy.gameObject);
            }
            Damage(Hero, 2);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, Read(Hero, "XP"));
            Click("Meele attack");
            Assert.AreEqual("Trainees1", Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite.name);
            Assert.AreEqual("TraineesPortraits1", GameObject.Find("Canvas/Health/Hero").GetComponent<Image>().sprite.name);
            yield return Snapshot("berserker");
            Tap(Cell(Enemies[0]));
            yield return Ready();
            Assert.IsEmpty(Enemies);
            Assert.AreEqual(4, Read(Hero, "XP"));
            Assert.AreEqual(true, Call(Find("AchievementsManager"), "CheckAchievement", "DoubleStrike"));
        }

        [UnityTest]
        public IEnumerator ExistingProfileRestoresRewardsAndResetRequiresConfirmation()
        {
            System.IO.Directory.CreateDirectory(_profile);
            System.IO.File.WriteAllText(System.IO.Path.Combine(_profile, "gameInfo.json"), @"{""newGame"":false}");
            System.IO.File.WriteAllText(System.IO.Path.Combine(_profile, "achievements.json"),
                @"{""Kill20"":3,""Kill10Range"":10,""Stage5"":1}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var progress = Find("AchievementsManager");
            foreach (string key in new[] { "SkipCycle", "Abbyss", "Health", "AxeRangeAttack" })
            {
                Assert.AreEqual(true, Call(progress, "CheckReward", key));
            }
            Assert.AreEqual(true, Call(progress, "CheckAchievement", "Stage4"));
            Assert.AreEqual(false, Read(progress, "IsRevealing"));
            StringAssert.IsMatch(@"""Stage4""\s*:\s*1", System.IO.File.ReadAllText(
                System.IO.Path.Combine(_profile, "achievements.json")));

            Click("Canvas/Buttons/Settings");
            Click("Canvas/Panel/BG/ResetProgress");
            yield return Snapshot("reset");
            Click("Canvas/SurePanel/No");
            Assert.AreEqual(false, Call(progress, "CheckReward", "PlayerArcher"));
            Rescue(1);
            Assert.AreEqual(false, Call(progress, "CheckReward", "PlayerArcher"));
            Click("Canvas/Panel/BG/ResetProgress");
            Click("Canvas/SurePanel/Yes");
            foreach (string key in new[] { "SkipCycle", "PlayerArcher", "Abbyss", "Health", "AxeRangeAttack" })
            {
                Assert.AreEqual(false, Call(progress, "CheckReward", key));
            }
            if (GameObject.Find("Canvas/Panel/BG/Close/Button"))
            {
                Click("Canvas/Panel/BG/Close/Button");
            }
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Assert.AreEqual("PlayerViking", Hero.GetType().Name);
        }

        [UnityTest]
        public IEnumerator ExistingThrowRewardRestoresActionWithoutFifthFloorPerks()
        {
            System.IO.Directory.CreateDirectory(_profile);
            System.IO.File.WriteAllText(System.IO.Path.Combine(_profile, "gameInfo.json"), @"{""newGame"":false}");
            System.IO.File.WriteAllText(System.IO.Path.Combine(_profile, "rewards.json"), @"{""AxeRangeAttack"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var progress = Find("AchievementsManager");
            Assert.AreEqual(true, Call(progress, "CheckAchievement", "Stage4"));
            Assert.AreEqual(false, Call(progress, "CheckAchievement", "Stage5"));
            Assert.AreEqual(false, Call(progress, "CheckReward", "Abbyss"));
            Assert.AreEqual(false, Read(progress, "IsRevealing"));
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(3, Read(Hero, "XP"));
            Assert.IsTrue(CanPress("RangeAttack"));
        }

        [UnityTest]
        public IEnumerator SkipThenDescendThroughAllRewardsAndRecoverThrownAxe()
        {
            using var audio = new AudibleSession();
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            var manager = Find("MSManager");
            var hero = Hero;
            var progress = Find("AchievementsManager");

            for (int floor = 1; floor < 20; floor++)
            {
                Assert.AreEqual(floor, Read(manager, "_stage"));
                Assert.AreSame(hero, Hero);
                Assert.IsNotEmpty(Enemies);
                if (floor <= 3)
                {
                    Assert.IsNull(GameObject.Find("RangeAttack"));
                    Assert.AreEqual(false, Call(progress, "CheckReward", "AxeRangeAttack"));
                }
                if (floor == 5)
                {
                    Assert.IsTrue((bool)Call(progress, "CheckReward", "Abbyss"));
                    Assert.AreEqual(true, Call(progress, "CheckReward", "EnemyArcher"));
                    Assert.AreEqual(true, Call(progress, "CheckReward", "Health"));
                    Assert.IsNotNull(GameObject.Find("RangeAttack"));
                }

                if (floor == 4)
                {
                    Assert.AreEqual("None", Read(Read(hero, "Build"), "Path").ToString());
                    Assert.AreEqual(false, Call(progress, "CheckAchievement", "Stage5"));
                    Assert.AreEqual(false, Call(progress, "CheckReward", "Health"));
                    Assert.AreEqual(false, Call(progress, "CheckReward", "Abbyss"));
                    Assert.AreEqual(false, Call(progress, "CheckReward", "EnemyArcher"));
                    Assert.IsTrue(CanPress("RangeAttack"));
                }
                if (floor == 5)
                {
                    // On floor five every enemy spawns beyond throwing distance.
                    var foe = (Component)Enemies[0];
                    var spot = LandscapeCells().First(c => (bool)Read(c, "CanEnemyEnter") &&
                        (bool)Read(c, "Hollow") && HexDistance(Cell(hero), c) == 3);
                    Call(Map, "MoveToCell", Cell(foe), spot, foe.gameObject);
                    Click("RangeAttack");
                    var legal = (IList)Read(Presenter, "GreenCells");
                    Assert.IsNotEmpty(legal);
                    var atRange = legal.Cast<object>().First(c => Read(c, "EntityInside") != null);
                    Assert.AreEqual(3, HexDistance(Cell(hero), atRange), "The first throw already has Thrower's reach");
                    yield return Snapshot("throw");
                    var speed = Time.timeScale;
                    Time.timeScale = 1;
                    float start = Time.time;
                    Tap(atRange);
                    yield return Until(() => !(bool)Read(Read(hero, "Model"), "IsHaveWeapon"), "throw lands");
                    Assert.Less(Time.time - start, .60f);
                    Time.timeScale = speed;
                    yield return Ready();
                    yield return Snapshot("empty-hand");
                    Assert.AreEqual(false, Read(Read(hero, "Model"), "IsHaveWeapon"));
                    Assert.AreEqual(2, Read(Read(hero, "Model"), "HandDamage"));
                    Click("SkipCycle");
                    yield return Ready();
                    Assert.AreEqual(true, Read(Read(hero, "Model"), "IsHaveWeapon"));
                    Assert.AreEqual(5, Read(Read(hero, "Model"), "HandDamage"));
                    yield return Snapshot("axe-returned");
                }
                if (floor == 5)
                {
                    Assert.AreEqual("Trainees3", hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite.name);
                    Assert.AreEqual("TraineesPortraits3", GameObject.Find("Canvas/Health/Hero").GetComponent<Image>().sprite.name);
                    yield return Snapshot("thrower");
                }
                if (floor == 17)
                {
                    Tap(Cell(hero));
                    yield return Snapshot("floor17");
                }
                // Exercise each real wave, death event, exit and card. Combat is covered separately.
                foreach (var target in Enemies.Cast<Component>().ToArray())
                {
                    Damage(target, 500);
                }
                yield return null;
                yield return ReadDiscoveries();
                Assert.IsEmpty(Enemies);
                var exit = ((int, int))Read(Model, "StairPosition");
                Tap(Call(Map, "GetCellWithXY", exit.Item1, exit.Item2));
                if (floor == 3)
                {
                    Assert.AreEqual(false, Call(progress, "CheckReward", "AxeRangeAttack"));
                    yield return AfterThirdFloor();
                }
                else if (floor == 4)
                {
                    yield return ReadDiscoveries("Выбор пути");
                    yield return Until(() => Find("RewardCard"), "path cards at floor five");
                }
                else
                {
                    yield return ReadDiscoveries();
                }
                var options = GameObject.Find("Canvas/RewardsPanel/Grid").GetComponentsInChildren<Button>();
                Assert.AreEqual(3, options.Length);
                if (floor == 4)
                {
                    yield return Snapshot("paths");
                }
                options[floor == 4 ? 2 : 0].onClick.Invoke();
                if (floor == 3)
                {
                    yield return Until(() => CanPress("OpenLock"), "throw discovery on the new floor");
                    Assert.AreEqual(4, Read(manager, "_stage"));
                    Assert.IsNotEmpty(Enemies);
                    Assert.AreEqual(true, Call(progress, "CheckReward", "AxeRangeAttack"));
                    Assert.AreEqual(false, Call(progress, "CheckReward", "Abbyss"));
                    Assert.IsNull(Find("RewardCard"), "No cards behind the throw discovery");
                    StringAssert.IsMatch(@"""AxeRangeAttack""\s*:\s*true", System.IO.File.ReadAllText(
                        System.IO.Path.Combine(_profile, "rewards.json")));
                    yield return ReadDiscoveries("Бросок топора");
                    Assert.IsNull(Find("RewardCard"));
                }
                yield return Ready();
                if (floor >= 4)
                {
                    Assert.AreEqual("Thrower", Read(Read(hero, "Build"), "Path").ToString());
                }
            }

            Assert.AreEqual(20, Read(manager, "_stage"));
            Assert.AreEqual(1, Enemies.Count);
            Assert.AreEqual("DungeonBoss", Enemies[0].GetType().Name);
            yield return Snapshot("boss");
            var theme = PlayingTheme("Siege");
            float oldSpeed = Time.timeScale;
            Time.timeScale = 1;
            Damage(hero, 200);
            Assert.IsFalse(theme.isPlaying);
            Assert.AreEqual(false, Read(hero, "CanAction"));
            Assert.IsNull(GameObject.Find("GameOverPanel"));
            yield return new WaitForSeconds(.42f);
            var tilt = hero.transform.Find("Saga").localEulerAngles.z;
            Assert.Greater(tilt, 15f);
            Time.timeScale = 0;
            yield return Snapshot("hero-fall");
            Assert.AreEqual(tilt, hero.transform.Find("Saga").localEulerAngles.z, .01f);
            Time.timeScale = oldSpeed;
            yield return Until(() => GameObject.Find("GameOverPanel"), "Defeat panel");
            var defeat = Find("MusicManager").GetComponents<AudioSource>()
                .Single(s => s.clip && s.clip.name == "DefeatSong");
            Assert.IsTrue(defeat.isPlaying);
            Assert.AreEqual(3.42f, defeat.clip.length, .05f);
            yield return new WaitForSeconds(0.35f);
            yield return Snapshot("defeat");
            Call(manager, "ReloadLevel");
            yield return Until(() => Find("MSManager") != manager && Map && Hero, "Restart after defeat");
            Assert.IsFalse(theme.isPlaying);
            PlayingTheme("Runelight");
            Assert.AreEqual(1, Read(Find("MSManager"), "_stage"));
            Assert.AreEqual("None", Read(Read(Hero, "Build"), "Path").ToString());
            Assert.AreEqual(5, Read(Hero, "XP"));
            Assert.IsNotNull(GameObject.Find("RangeAttack"));
            yield return Ready();
            Click("Pause");
            yield return Snapshot("pause");
            Click("PausePanel/Achievements");
            yield return Snapshot("achievements");
            var list = GameObject.Find("Image/Scroll View").GetComponent<ScrollRect>();
            list.verticalNormalizedPosition = 0;
            yield return Snapshot("achievements-end");
            var buttons = GameObject.Find("Image/Buttons").transform;
            Assert.IsFalse(buttons.Find("Archer").gameObject.activeInHierarchy);
            Assert.AreEqual(2, buttons.Cast<Transform>().Count(button => button.gameObject.activeInHierarchy));
            foreach (var category in new[] { "Warrior", "Common" })
            {
                Click("Image/Buttons/" + category);
                yield return null;
                Assert.IsTrue(list.content.childCount > 0);
                yield return Snapshot("ach-" + category);
            }
            Click("Image/Close/Button");
            Assert.IsFalse(list.gameObject.activeInHierarchy);
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private const int TurnLimitPerFloor = 48;
        private enum Turn { Move, Wait, Melee, Ranged }

        [UnityTest]
        public IEnumerator VikingFightsThroughFiveFloorsUsingOnlyLegalActions()
        {
            bool fullRun = Environment.GetEnvironmentVariable("VIKING_FULL_PLAYTEST") == "1";
            int seed = fullRun && int.TryParse(Environment.GetEnvironmentVariable("VIKING_PLAYTEST_SEED"), out int value)
                ? value : 712;
            if (fullRun)
            {
                UnityEngine.Random.InitState(seed);
            }

            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            // Isolate healing and tactics on a returning Viking without repeating four unrelated builds.
            if (fullRun && Environment.GetEnvironmentVariable("VIKING_BERSERKER_ONLY") == "1")
            {
                var progress = Find("AchievementsManager");
                foreach (string key in new[] { "FirstBlood", "Stage5", "Stage10" })
                {
                    Call(progress, "AddProgress", key, 1f);
                }
                yield return ReadDiscoveries();
                Click("Canvas/Buttons/Start");
                yield return Loaded("TutorScene");
                UnityEngine.Random.InitState(seed);
                Call(Find("TutorManager"), "SkipTutor");
                yield return Loaded("SampleScene");
                yield return Ready();
                Assert.AreEqual(7, Read(Hero, "XP"));
                yield return PlayCampaign("Berserker", 20, seed);
                yield break;
            }
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return PlayCampaign("Guardian", fullRun ? 20 : 5, null);
            if (!fullRun)
            {
                yield break;
            }

            // Earn the archer through actual axe kills. Repeat Guardian with the same permanent perks as
            // the other Vikings, retaining the fresh-profile run above as a separate baseline.
            foreach (var path in new[] { "Thrower", "Berserker", "Guardian", "Sniper", "Scout" })
            {
                yield return Until(() => GameObject.Find("Canvas/GameOverPanel").GetComponent<CanvasGroup>().alpha >= 1,
                    "End screen before " + path);
                Click("Canvas/GameOverPanel/Return");
                yield return Loaded("Menu");
                bool archer = IsArcherPath(path);
                bool unlocked = (bool)Call(Find("AchievementsManager"), "CheckReward", "PlayerArcher");
                Assert.IsTrue(!archer || unlocked, "No ten ranged kills across four Viking runs");
                UnityEngine.Random.InitState(seed);
                Click("Canvas/Buttons/Start");
                if (unlocked)
                {
                    if (archer)
                    {
                        Click("Canvas/SelectPlayerPanel/BG/Buttons/Right");
                    }
                    var card = archer ? "Archer" : "Viking";
                    Click($"Canvas/SelectPlayerPanel/BG/Cards/{card}/Play");
                }
                yield return Loaded("SampleScene");
                yield return PlayCampaign(path, 20, seed);
            }
        }

        private static bool IsArcherPath(string path) => path == "Sniper" || path == "Scout";

        private static IEnumerator PlayCampaign(string path, int lastFloor, int? seed)
        {
            yield return Ready();
            var manager = Find("MSManager");
            var hero = Hero;
            bool archer = IsArcherPath(path);
            Assert.AreEqual(archer ? "PlayerArcher" : "PlayerViking", hero.GetType().Name);
            var label = seed.HasValue ? path : "FirstGuardian";
            bool tactical = path == "Berserker" && Environment.GetEnvironmentVariable("VIKING_TACTICAL_BERSERKER") == "1";
            if (tactical) label = "TacticalBerserker";
            int totalTurns = 0;
            int shots = 0;
            int melee = 0;
            int totalWaits = 0;
            Debug.Log($"Playtest start path={label} hp={Read(hero, "XP")} seed={seed}");
            for (int floor = 1; floor <= lastFloor; floor++)
            {
                Assert.AreEqual(floor, Read(manager, "_stage"));
                Assert.AreSame(hero, Hero);
                int startingHealth = (int)Read(hero, "XP");
                int wave = Enemies.Count;
                Assert.Positive(wave);
                int turns = 0;
                int waits = 0;
                bool waited = false;
                while (Enemies.Count > 0 && (int)Read(hero, "XP") > 0)
                {
                    Assert.Less(turns, TurnLimitPerFloor, $"Stuck on floor {floor} with {Enemies.Count} enemies");
                    var action = PlayTurn(hero, archer, waited, tactical);
                    turns++;
                    if (action == Turn.Ranged) shots++;
                    if (action == Turn.Melee) melee++;
                    waited = action == Turn.Wait;
                    if (waited)
                    {
                        waits++;
                    }
                    yield return Until(() => (int)Read(hero, "XP") <= 0 ||
                        ((bool)Read(hero, "CanAction") && !(bool)Read(hero, "IsBusy")),
                        $"Player control on floor {floor}, turn {turns}");
                    yield return ReadDiscoveries();
                }

                int health = (int)Read(hero, "XP");
                totalTurns += turns;
                totalWaits += waits;
                string summary = $"path={label} total={totalTurns} shots={shots} melee={melee} waits={totalWaits}";
                int remaining = Enemies.Cast<Component>().Sum(enemy => (int)Read(enemy, "XP"));
                Debug.Log($"Playtest floor={floor} foes={wave} left={Enemies.Count} hp={startingHealth}->{health} " +
                    $"turns={turns} waits={waits} total={totalTurns} path={label} enemyHp={remaining}");
                if (health <= 0)
                {
                    yield return Until(() => (bool)Read(manager, "_ended"), "Defeat");
                    Debug.Log($"Playtest defeat floor={floor} {summary} enemyHp={remaining}");
                    Assert.IsTrue(lastFloor == 20 && (floor > 5 || seed.HasValue), $"{label} died on floor {floor}");
                    yield break;
                }

                Assert.IsEmpty(Enemies);
                if (floor == 1)
                {
                    Assert.AreEqual(startingHealth, health, "The opening encounter should be safe");
                    Assert.IsNotNull(GameObject.Find("SkipCycle"));
                }
                var exit = ((int, int))Read(Model, "StairPosition");
                Tap(Call(Map, "GetCellWithXY", exit.Item1, exit.Item2));
                if (floor == 20)
                {
                    yield return Until(() => (bool)Read(manager, "_ended"), "Victory");
                    Assert.AreEqual(true, Call(Find("AchievementsManager"), "CheckAchievement", "Finall"));
                    Debug.Log($"Playtest victory hp={health} {summary}");
                    yield break;
                }

                // Reset only the layout seed so a longer fight does not shift all subsequent maps.
                if (seed.HasValue) UnityEngine.Random.InitState(seed.Value + floor);
                yield return ReadDiscoveries();
                ChooseReward(floor, health, path, tactical);
                yield return Ready();
                Assert.AreEqual(floor + 1, Read(manager, "_stage"));
                if (floor >= 3)
                {
                    Assert.AreEqual(path, Read(Read(hero, "Build"), "Path").ToString());
                }
            }
        }

        private static Turn AttackCell(object target, Turn attack)
        {
            Click(attack == Turn.Melee ? "Meele attack" : "RangeAttack");
            Assert.Contains(target, (IList)Read(Presenter, "GreenCells"));
            Tap(target);
            return attack;
        }

        private static Turn WaitTurn()
        {
            Click("SkipCycle");
            return Turn.Wait;
        }

        // Move toward shooters while avoiding their visible attack lines. If a safe approach
        // is blocked, wait once under cover or sidestep out of crossfire.
        private static Turn ApproachShooter(object current, Component[] targets, bool waited)
        {
            bool Shooter(Component enemy) => enemy.GetType().Name is "Archer" or "Mag";
            bool Threatens(Component enemy, object cell) => Shooter(enemy)
                ? (bool)Call(enemy, "CanShootPlayer", Cell(enemy), cell)
                : HexDistance(Cell(enemy), cell) == 1;
            int Exposure(object cell) => targets.Count(enemy => Threatens(enemy, cell));
            int danger = Exposure(current);
            if (!waited && danger == 0 &&
                targets.Any(enemy => !Shooter(enemy) && HexDistance(Cell(enemy), current) == 2))
            {
                return WaitTurn();
            }
            if (danger > 0 && targets.Length == 1)
            {
                return AttackCell(Cell(targets[0]), Turn.Ranged);
            }
            Tap(current);
            var moves = ((IList)Read(Presenter, "GreenCells")).Cast<object>().ToArray();
            foreach (var target in targets.OrderByDescending(Shooter).ThenByDescending(enemy => Threatens(enemy, current)))
            {
                var goal = Cell(target);
                var next = Call(Presenter, "NextStepToward", current, goal);
                if (next == null) continue;
                var step = moves.Where(cell => cell == next || HexDistance(cell, goal) < HexDistance(current, goal))
                    .OrderBy(Exposure).ThenBy(cell => HexDistance(cell, goal)).ThenByDescending(cell => cell == next)
                    .FirstOrDefault();
                if (step == null) continue;
                if (Exposure(step) > 0)
                {
                    if (danger == 0 && !waited) return WaitTurn();
                    if (danger > 0)
                    {
                        step = moves.Where(cell => Exposure(cell) == 0)
                            .OrderBy(cell => HexDistance(cell, goal)).FirstOrDefault() ?? step;
                    }
                }
                Tap(step);
                return Turn.Move;
            }
            Assert.Fail("No legal approach to the enemy wave");
            return Turn.Move;
        }

        private static Turn PlayTurn(Component hero, bool archer, bool waited, bool tactical)
        {
            var current = Cell(hero);
            var targets = Enemies.Cast<Component>().OrderBy(enemy => HexDistance(current, Cell(enemy)))
                .ThenBy(enemy => (int)Read(enemy, "XP")).ToArray();
            var nearest = Cell(targets[0]);
            int distance = HexDistance(current, nearest);
            var build = Read(hero, "Build");
            string path = Read(build, "Path").ToString();
            bool boss = targets[0].GetType().Name == "DungeonBoss";
            if (archer)
            {
                int arrows = (int)Read(build, "Arrows");
                int knife = (int)Read(Read(hero, "Model"), "HandDamage") + (int)Read(build, "DamageUpgrades");
                bool canStab = distance == 1 && GameObject.Find("Meele attack");
                if (canStab && ((int)Read(targets[0], "XP") <= knife || (boss && arrows == 0)))
                {
                    return AttackCell(nearest, Turn.Melee);
                }
                if (arrows > 0 && distance <= 2)
                {
                    return AttackCell(nearest, Turn.Ranged);
                }
                bool stepReloads = path == "Scout" && (int)Read(build, "Steps") == 1;
                bool canAim = path == "Sniper" && !(bool)Read(build, "IsAiming");
                if ((distance <= 2 && !stepReloads) ||
                    (distance > 2 && !stepReloads && (canAim || arrows < Math.Min(5, targets.Length))))
                {
                    return WaitTurn();
                }
            }
            else
            {
                bool armed = (bool)Read(Read(hero, "Model"), "IsHaveWeapon");
                if (path == "Thrower" && !armed)
                {
                    return WaitTurn();
                }
                if (distance == 1)
                {
                    return AttackCell(nearest, Turn.Melee);
                }
                if (tactical && path == "Berserker" && targets.Any(enemy => enemy.GetType().Name is "Archer" or "Mag"))
                {
                    return ApproachShooter(current, targets, waited);
                }
                // Keep the axe for a second adjacent target and healing when playing Berserker.
                bool thrower = path == "Thrower";
                bool finishingThrow = targets.Length == 1 && !boss && path != "Berserker";
                if (armed && GameObject.Find("RangeAttack") && (thrower || finishingThrow) &&
                    distance <= (thrower ? 3 : 2))
                {
                    return AttackCell(nearest, Turn.Ranged);
                }
                // Do not wait twice behind an obstacle at a geometric distance of two.
                if (!waited && distance == 2 && targets[0].GetType().Name == "Warrior" && GameObject.Find("SkipCycle"))
                {
                    return WaitTurn();
                }
            }

            Tap(current);
            var moves = (IList)Read(Presenter, "GreenCells");
            // A scout can reload by sidestepping out of reach, including next to a melee enemy.
            if (archer && distance <= 2)
            {
                var safe = moves.Cast<object>().OrderByDescending(cell =>
                    targets.Min(enemy => HexDistance(cell, Cell(enemy)))).FirstOrDefault();
                if (safe == null) return WaitTurn();
                Tap(safe);
                return Turn.Move;
            }
            foreach (var target in targets)
            {
                var next = Call(Presenter, "NextStepToward", current, Cell(target));
                if (next != null && moves.Contains(next))
                {
                    Tap(next);
                    return Turn.Move;
                }
            }
            Assert.Fail("No legal advance toward any enemy");
            return Turn.Move;
        }

        private static int HexDistance(object from, object to)
        {
            int fromColumn = (int)Read(from, "X");
            int toColumn = (int)Read(to, "X");
            int dx = Math.Abs(fromColumn - toColumn);
            int dy = Math.Abs(2 * ((int)Read(from, "Y") - (int)Read(to, "Y")) + fromColumn % 2 - toColumn % 2);
            return Math.Max(dx, (dx + dy) / 2);
        }

        private static void ChooseReward(int floor, int health, string path, bool tactical)
        {
            var grid = GameObject.Find("Canvas/RewardsPanel/Grid");
            Assert.IsNotNull(grid, $"Rewards on floor {floor}");
            var cards = grid.GetComponentsInChildren<Button>().ToDictionary(
                button => (string)Read(Read(button.GetComponent(GameType("RewardCard")), "_reward"), "Name"));
            Assert.AreEqual(floor == 3 && IsArcherPath(path) ? 2 : 3, cards.Count);
            string pathTitle = path switch
            {
                "Guardian" => "Страж",
                "Berserker" => "Берсерк",
                "Thrower" => "Метатель",
                "Sniper" => "Снайпер",
                "Scout" => "Следопыт",
                _ => throw new ArgumentOutOfRangeException(nameof(path))
            };
            string[] priorities = tactical
                ? new[] { pathTitle, "Лечение", "Закалка", "Заточка", "Оберег" }
                : new[] { pathTitle, "Лечение", "Заточка", "Закалка", "Оберег" };
            foreach (string name in priorities)
            {
                if (!cards.TryGetValue(name, out var button))
                {
                    continue;
                }
                // Seven hearts only cover three unblocked enemy hits for a Berserker.
                if (name == "Лечение" && health > (tactical ? 7 : 3) && cards.ContainsKey("Закалка"))
                {
                    continue;
                }
                Assert.IsTrue(button.IsInteractable());
                button.onClick.Invoke();
                return;
            }
            Assert.Fail($"Unexpected rewards on floor {floor}");
        }
    }
}
#endif

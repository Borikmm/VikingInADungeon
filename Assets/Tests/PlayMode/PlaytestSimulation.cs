#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
                foreach (string key in new[] { "FirstBlood", "Stage4", "Stage5", "Stage10" })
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
                Assert.AreEqual(5, Read(Hero, "XP"));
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

            // Each path starts a separate run. Recruitment is covered in the encounter tests.
            foreach (var path in new[] { "Thrower", "Berserker", "Guardian", "Sniper", "Scout" })
            {
                yield return Until(() => CanPress("Canvas/GameOverPanel/Return") || CanPress("HubContinue") ||
                    CanPress("NewRun"), "Tally completed");
                bool atBoss = CanPress("NewRun");
                if (atBoss)
                {
                    Click("NewRun");
                    if (CanPress("Canvas/SelectPlayerPanel/BG/Cards/Viking/Play"))
                    {
                        Click("Canvas/SelectPlayerPanel/BG/Cards/Viking/Play");
                    }
                    if (CanPress("ConfirmRestart")) Click("ConfirmRestart");
                    yield return Until(() => CanPress("Canvas/GameOverPanel/Return") || CanPress("HubContinue"),
                        "settle previous run");
                }
                if (CanPress("HubContinue"))
                {
                    Click("HubContinue");
                    Click("VisitHub");
                    yield return Loaded("Menu");
                    if (GameObject.Find("Tour")) yield return CloseHubIntro();
                    yield return Until(() => CanPress("HubBack"), "first hub visit");
                    Click("HubBack");
                    yield return null;
                }
                else
                {
                    Click("Canvas/GameOverPanel/Return");
                    yield return Loaded("Menu");
                }
                bool archer = IsArcherPath(path);
                if (archer) Rescue(1);
                bool unlocked = (bool)Call(Find("AchievementsManager"), "CheckReward", "PlayerArcher");
                Assert.IsTrue(!archer || unlocked, "Archer not rescued");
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
            var archerPolicy = archer ? Environment.GetEnvironmentVariable("VIKING_CAUTIOUS_ARCHER") : null;
            if (archerPolicy == "1") label = "Cautious" + path;
            if (archerPolicy == "hybrid") label = "Hybrid" + path;
            int totalTurns = 0;
            int shots = 0;
            int melee = 0;
            int totalWaits = 0;
            int lootSteps = 0;
            Debug.Log($"Playtest start path={label} hp={Read(hero, "XP")} seed={seed}");
            for (int floor = 1; floor <= lastFloor; floor++)
            {
                Assert.AreEqual(floor, Read(manager, "_stage"));
                Assert.AreSame(hero, Hero);
                // Capture late waves with the actual inventory, unlocks and quests of this run.
                if (floor is 18 or 20 || (archer && floor == 9))
                {
                    yield return Snapshot($"campaign-{label}-{floor}");
                }
                int startingHealth = (int)Read(hero, "XP");
                int minimumHealth = startingHealth;
                int wave = Enemies.Count;
                Assert.AreEqual(GameType("RunFloors").GetMethod("EnemyCount").Invoke(null, new object[] { floor }),
                    wave, $"Incorrect enemy count on floor {floor}");
                int turns = 0;
                int waits = 0;
                bool waited = false;
                var approaches = new HashSet<string>();
                Component chase = null;
                string Position(object cell) => $"{Read(cell, "X")},{Read(cell, "Y")}";
                while (Enemies.Count > 0 && (int)Read(hero, "XP") > 0)
                {
                    // When a safe detour returns to the same board, commit to a shortest legal route.
                    var foes = Enemies.Cast<Component>().ToArray();
                    var board = Position(Cell(hero)) + " vs " + string.Join(" ", foes.Select(foe =>
                        $"{foe.GetType().Name}@{Position(Cell(foe))}/{Read(foe, "XP")}"));
                    if (turns >= TurnLimitPerFloor)
                    {
                        yield return Snapshot($"limit-{label}-{floor}");
                        Assert.Fail($"Stuck on floor {floor} after {turns} turns: {board}");
                    }
                    if (turns >= TurnLimitPerFloor - 10)
                    {
                        Debug.Log($"Playtest long turn={turns} floor={floor} path={label} board={board}");
                    }
                    // Reflected damage can kill a pursuer's target mid-move. Pooled enemies remain non-null.
                    if (chase && !foes.Contains(chase))
                    {
                        chase = null;
                        approaches.Clear();
                    }
                    if (!waited && !chase && !approaches.Add(board))
                    {
                        chase = foes.OrderBy(foe => HexDistance(Cell(hero), Cell(foe))).First();
                        Debug.Log($"Playtest pursuit path={label} floor={floor} turn={turns} board={board}");
                        yield return Snapshot($"pursuit-{label}-{floor}-{turns}");
                    }
                    var action = PlayTurn(hero, archer, waited, tactical, chase);
                    if (action is Turn.Melee or Turn.Ranged)
                    {
                        chase = null;
                        approaches.Clear();
                    }
                    turns++;
                    if (action == Turn.Ranged) shots++;
                    if (action == Turn.Melee) melee++;
                    waited = action == Turn.Wait;
                    if (waited)
                    {
                        waits++;
                    }
                    yield return Until(() => (int)Read(hero, "XP") <= 0 || floor == 20 && Enemies.Count == 0 ||
                        GameObject.Find("Guide-Armor") || ((bool)Read(hero, "CanAction") && !(bool)Read(hero, "IsBusy")),
                        $"Player control on floor {floor}, turn {turns}");
                    minimumHealth = Math.Min(minimumHealth, (int)Read(hero, "XP"));
                    yield return ReadDiscoveries();
                    // A first blue heart can appear mid-fight, after the floor entry checks.
                    if (GameObject.Find("Guide-Armor"))
                    {
                        yield return Lesson("Armor");
                        yield return Until(() => (bool)Read(hero, "CanAction") && !(bool)Read(hero, "IsBusy"),
                            "player control after the armour lesson");
                    }
                }

                int health = (int)Read(hero, "XP");
                totalTurns += turns;
                totalWaits += waits;
                string summary = $"path={label} total={totalTurns} shots={shots} melee={melee} waits={totalWaits} lootSteps={lootSteps}";
                int remaining = Enemies.Cast<Component>().Sum(enemy => (int)Read(enemy, "XP"));
                Debug.Log($"Playtest floor={floor} foes={wave} left={Enemies.Count} hp={startingHealth}->{health} " +
                    $"turns={turns} waits={waits} total={totalTurns} path={label} enemyHp={remaining} minHp={minimumHealth}");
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
                var stairs = Call(Map, "GetCellWithXY", exit.Item1, exit.Item2);
                if (floor is >= 2 and < 20)
                {
                    yield return CollectNearbyLoot(hero, stairs, () => lootSteps++);
                }
                if (floor != 20) Tap(stairs);
                if (floor == 20)
                {
                    yield return Until(() => CanPress("ContinueRun"), "Victory");
                    Assert.AreEqual(true, Call(Find("AchievementsManager"), "CheckAchievement", "Finall"));
                    Debug.Log($"Playtest victory hp={health} {summary}");
                    yield break;
                }

                // Reset only the layout seed so a longer fight does not shift all subsequent maps.
                if (seed.HasValue) UnityEngine.Random.InitState(seed.Value + floor);
                yield return ReadDiscoveries();
                if (floor == 3) yield return AfterThirdFloor();
                ChooseReward(floor, (int)Read(hero, "XP"), path, tactical, archerPolicy);
                yield return Ready();
                Assert.AreEqual(floor + 1, Read(manager, "_stage"));
                if (floor >= 4)
                {
                    Assert.AreEqual(path, Read(Read(hero, "Build"), "Path").ToString());
                }
                if (floor == 3 && !archer)
                {
                    Assert.IsTrue(CanPress("RangeAttack"), "Every Viking can throw at the start of floor four");
                }
            }
        }

        private static IEnumerator CollectNearbyLoot(Component hero, object stairs, Action walked)
        {
            // Walking after a fight costs real input. Count those steps separately from combat.
            int steps = 0;
            var items = LandscapeCells().Where(cell => (Component)Read(cell, "Pickup"))
                .OrderBy(cell => HexDistance(Cell(hero), cell)).ToArray();
            foreach (var item in items)
            {
                var pickup = (Component)Read(item, "Pickup");
                if (!pickup)
                {
                    continue;
                }
                var build = Read(hero, "Build");
                bool power = (int)Read(build, "StrikeRunes") < 2;
                bool shield = (int)Read(build, "ShieldRunes") < 2;
                if (Read(pickup, "Kind").ToString() switch
                    {
                        "Power" => !power,
                        "Shield" => !shield,
                        "Heart" => (int)Read(hero, "XP") == (int)Read(hero, "MaxHealth"),
                        _ => !power && !shield
                    })
                {
                    continue;
                }
                while (!ReferenceEquals(Cell(hero), item) && steps < 8)
                {
                    var current = Cell(hero);
                    var next = Call(Presenter, "NextStepToward", current, item);
                    if (next == null || next == stairs)
                    {
                        break;
                    }
                    Tap(current);
                    Assert.Contains(next, (IList)Read(Presenter, "GreenCells"));
                    Tap(next);
                    yield return Ready();
                    Assert.AreSame(next, Cell(hero), "Step toward visible loot");
                    walked();
                    steps++;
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

        private static bool Shooter(Component enemy) => enemy.GetType().Name is "Archer" or "Mag";

        private static bool Threatens(Component enemy, object cell) => Shooter(enemy)
            ? (bool)Call(enemy, "CanShootPlayer", Cell(enemy), cell)
            : HexDistance(Cell(enemy), cell) == 1;

        // Use the enemy's visible firing pattern. Commit to an approach after waiting once.
        private static Turn Approach(object current, Component[] targets, bool waited, bool tactical, Component chase, int range)
        {
            int Exposure(object cell) => targets.Where(enemy => Threatens(enemy, cell))
                .Sum(enemy => (int)Read(enemy, "Damage"));
            int danger = Exposure(current);
            if (!chase && !waited && danger == 0 && GameObject.Find("SkipCycle") &&
                targets.Any(enemy => !Shooter(enemy) && HexDistance(Cell(enemy), current) == 2))
            {
                return WaitTurn();
            }
            Tap(current);
            var moves = ((IList)Read(Presenter, "GreenCells")).Cast<object>().ToArray();
            if (chase)
            {
                // A shooter on the opposite lip of a chasm may be in range after a single step.
                var direct = moves.Where(cell => HexDistance(cell, Cell(chase)) <= range)
                    .OrderBy(Exposure).FirstOrDefault() ?? Call(Presenter, "NextStepToward", current, Cell(chase));
                if (direct != null && moves.Contains(direct))
                {
                    Tap(direct);
                    return Turn.Move;
                }
            }
            foreach (var target in targets.OrderByDescending(enemy => Threatens(enemy, current))
                         .ThenByDescending(enemy => tactical && Shooter(enemy)))
            {
                var goal = Cell(target);
                var next = Call(Presenter, "NextStepToward", current, goal);
                if (next == null) continue;
                var step = moves.Where(cell => cell == next || HexDistance(cell, goal) < HexDistance(current, goal))
                    .OrderBy(Exposure).ThenByDescending(cell => (Component)Read(cell, "Pickup") != null)
                    .ThenByDescending(cell => cell == next)
                    .FirstOrDefault();
                if (step == null) continue;
                if (Exposure(step) > 0)
                {
                    if (danger == 0 && !waited && GameObject.Find("SkipCycle")) return WaitTurn();
                    if (danger > 0 && tactical)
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

        private static Turn PlayTurn(Component hero, bool archer, bool waited, bool tactical, Component chase)
        {
            var current = Cell(hero);
            int Distance(Component enemy) => HexDistance(current, Cell(enemy));
            int Health(Component enemy) => (int)Read(enemy, "XP");
            var targets = Enemies.Cast<Component>().OrderBy(Distance).ThenBy(Health).ToArray();
            int distance = Distance(targets[0]);
            var build = Read(hero, "Build");
            string path = Read(build, "Path").ToString();
            bool boss = targets[0].GetType().Name == "DungeonBoss";
            int Melee(int value, bool armed) => (int)Call(build, "PreviewAttack", value, armed);

            // Avoid losing a turn to a tank if a more dangerous foe can be removed now.
            Component Target(int range, int damage) => targets.Where(enemy => Distance(enemy) <= range)
                .OrderByDescending(enemy => Health(enemy) <= damage)
                .ThenByDescending(enemy => Threatens(enemy, current))
                .ThenByDescending(enemy => (int)Read(enemy, "Damage"))
                .ThenByDescending(Shooter)
                .ThenByDescending(Health).FirstOrDefault();

            if (boss && (Color)Read(current, "ColorNow") == Color.red)
            {
                Tap(current);
                var safe = ((IList)Read(Presenter, "GreenCells")).Cast<object>()
                    .Where(cell => (Color)Read(cell, "ColorNow") != Color.red)
                    .OrderBy(cell => HexDistance(cell, Cell(targets[0]))).FirstOrDefault();
                Assert.IsNotNull(safe, "The boss left no safe step");
                Tap(safe);
                return Turn.Move;
            }
            if (archer)
            {
                int arrows = (int)Read(build, "Arrows");
                int knife = Melee(boss ? 2 : 1, false);
                bool canStab = distance == 1 && GameObject.Find("Meele attack");
                int shot = (int)Read(build, "ShotDamage");
                var aim = Target(2, shot);
                bool shield = boss && (int)Read(targets[0].GetComponent(GameType("TankStage")), "_armorRemain") > 0;
                if (canStab && (shield || arrows == 0 || (Distance(aim) == 1 && Health(aim) <= knife)))
                {
                    return AttackCell(Cell(Target(1, knife)), Turn.Melee);
                }
                if (arrows > 0 && aim)
                {
                    return AttackCell(Cell(aim), Turn.Ranged);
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
                bool thrower = path == "Thrower";
                int axe = Melee(boss ? 5 : 1, true);
                int hand = Melee(1, false);
                var close = Target(1, armed ? axe : hand);
                if (thrower && !armed && (!close || Health(close) > hand))
                {
                    return WaitTurn();
                }
                if (close)
                {
                    return AttackCell(Cell(close), Turn.Melee);
                }
                if (armed && GameObject.Find("RangeAttack"))
                {
                    int thrown = (int)Call(build, "PreviewThrow", boss ? 7 : 2);
                    var target = Target(thrower ? 3 : 2, thrown);
                    bool canFinish = target && Health(target) <= thrown;
                    bool saveAxe = path == "Berserker" && !tactical && targets.Length > 1;
                    // End a chase over a ravine with a throw, even if a distant shooter is still alive.
                    if (chase && canFinish && targets.All(Shooter))
                    {
                        return AttackCell(Cell(target), Turn.Ranged);
                    }
                    if (target && (thrower || (canFinish && !saveAxe &&
                        (targets.Length == 1 || (Shooter(target) && Threatens(target, current) &&
                        targets.All(enemy => enemy == target || Health(enemy) == 1))))))
                    {
                        return AttackCell(Cell(target), Turn.Ranged);
                    }
                }
            }

            // A scout can reload by sidestepping out of reach, including next to a melee enemy.
            if (archer && distance <= 2)
            {
                Tap(current);
                var moves = (IList)Read(Presenter, "GreenCells");
                var safe = moves.Cast<object>().Where(cell => !targets.Any(enemy => Threatens(enemy, cell)))
                    .OrderByDescending(cell =>
                    targets.Min(enemy => HexDistance(cell, Cell(enemy)))).FirstOrDefault();
                if (safe == null) return WaitTurn();
                Tap(safe);
                return Turn.Move;
            }
            int reach = archer || (bool)Read(Read(hero, "Model"), "IsHaveWeapon") && CanPress("RangeAttack")
                ? path == "Thrower" ? 3 : 2
                : 1;
            return Approach(current, targets, waited, tactical, chase, reach);
        }

        private static int HexDistance(object from, object to)
        {
            int fromColumn = (int)Read(from, "X");
            int toColumn = (int)Read(to, "X");
            int dx = Math.Abs(fromColumn - toColumn);
            int dy = Math.Abs(2 * ((int)Read(from, "Y") - (int)Read(to, "Y")) + fromColumn % 2 - toColumn % 2);
            return Math.Max(dx, (dx + dy) / 2);
        }

        private static void ChooseReward(int floor, int health, string path, bool tactical, string archerPolicy)
        {
            var grid = GameObject.Find("Canvas/RewardsPanel/Grid");
            Assert.IsNotNull(grid, $"Rewards on floor {floor}");
            // The simulation ranks effects even though the catalogue has a separate card for each value.
            var cards = grid.GetComponentsInChildren<Button>().ToDictionary(button =>
            {
                var option = RewardOf(button);
                return Read(option, "Id") switch
                {
                    "heal2" or "heal3" or "heal4" => "Лечение",
                    "speed1" or "speed2" => "Двойной ход",
                    _ => (string)Read(option, "Name")
                };
            });
            int slots = 3 + ((bool)JourneyValue("BossReward") ? 1 : 0) +
                ((int)Read(ExpeditionState(), "TempleLevel") > 0 ? 1 : 0);
            Assert.AreEqual(floor == 4 ? (IsArcherPath(path) ? 2 : 3) : slots, cards.Count);
            string pathTitle = path switch
            {
                "Guardian" => "Страж",
                "Berserker" => "Берсерк",
                "Thrower" => "Метатель",
                "Sniper" => "Снайпер",
                "Scout" => "Следопыт",
                _ => throw new ArgumentOutOfRangeException(nameof(path))
            };
            bool cautious = archerPolicy is "1" or "hybrid";
            bool prioritizeHealth = tactical || archerPolicy == "1" || (archerPolicy == "hybrid" && floor > 6);
            string[] priorities = prioritizeHealth
                ? new[] { pathTitle, "Лечение", "Закалка", "Заточка", "Двойной ход", "Доспех", "Оберег" }
                : new[] { pathTitle, "Лечение", "Заточка", "Закалка", "Двойной ход", "Доспех", "Оберег" };
            bool armorFirst = Environment.GetEnvironmentVariable("VIKING_ARMOR_FIRST") == "1";
            if (armorFirst)
            {
                priorities = new[] { pathTitle, "Доспех", "Заточка", "Двойной ход", "Закалка", "Лечение", "Оберег" };
            }
            if (floor % 5 == 0)
            {
                var upgrades = new[] { "Оплот", "Стойкость", "Размах", "Засада", "На бегу",
                    "Отпор", "Боевой клич", "Ловкость", "Колчан", "Прыть" };
                priorities = upgrades.SelectMany(skill => cards.Keys.Where(key => key.StartsWith(skill)))
                    .Concat(priorities).ToArray();
            }
            // Use existing cards only. Compare a larger health pool and emergency healing to extra damage.
            if ((cautious || armorFirst) && health <= 2 && cards.ContainsKey("Лечение"))
            {
                priorities = new[] { "Лечение" }.Concat(priorities).ToArray();
            }
            foreach (string name in priorities)
            {
                if (!cards.TryGetValue(name, out var button))
                {
                    continue;
                }
                // Seven hearts only cover three unblocked enemy hits for a Berserker.
                if (name == "Лечение" && health > (tactical ? 7 : cautious ? 2 : 3) && cards.ContainsKey("Закалка"))
                {
                    continue;
                }
                Assert.IsTrue(button.IsInteractable());
                button.onClick.Invoke();
                return;
            }
            // The hand can consist entirely of shared or path talents. Pick a legal card in this hand.
            Assert.AreNotEqual(4, floor, "A path must always be available on its selection screen");
            Button fallback = cards.Values.FirstOrDefault(b => (string)Read(RewardOf(b), "Id") == "strike") ??
                cards.Values.FirstOrDefault(b => Read(RewardOf(b), "TalentOwner")?.ToString() == path) ??
                cards.Values.First();
            Assert.IsTrue(fallback.IsInteractable());
            fallback.onClick.Invoke();
        }
    }
}
#endif

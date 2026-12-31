#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private string _previousProfile;
        private string _profile;
        private float _speed;
        private UnityEngine.Random.State _random;
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static Component Find(string name) => (Component)UnityEngine.Object.FindAnyObjectByType(GameType(name));
        private static object Read(object target, string name) =>
            target.GetType().GetField(name, Members)?.GetValue(target) ??
            target.GetType().GetProperty(name, Members)?.GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
        private static Component Map => Find("Map");
        private static object Model => Read(Map, "Model");
        private static Component Hero => (Component)Read(Model, "Player");
        private static object Presenter => Read(Map, "Presenter");
        private static IList Enemies => (IList)Read(Map, "entitiesOnMap");
        private static object Cell(object actor) => Read(actor, "ThisMapSell");
        private static void Tap(object cell) => Call(Presenter, "OnCellClicked", Read(cell, "X"), Read(cell, "Y"));

        [SetUp]
        public void SetUp()
        {
            SeenGuides.Clear();
            _previousProfile = Environment.GetEnvironmentVariable("VIKING_TEST_PROFILE");
            var id = Guid.NewGuid().ToString("N");
            _profile = Path.Combine(Application.temporaryCachePath, "VikingTests", id);
            Environment.SetEnvironmentVariable("VIKING_TEST_PROFILE", id);
            Assert.That(GameType("GameInfoManager").GetProperty("SaveDirectory").GetValue(null), Is.EqualTo(_profile));
            _speed = Time.timeScale;
            _random = UnityEngine.Random.state;
            UnityEngine.Random.InitState(712);
            Time.timeScale = 8;
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            // Delayed tutorial lines and fades belong to this scene and its disposable profile.
            Type.GetType("DG.Tweening.DOTween, DOTween", true)
                .GetMethod("KillAll", new[] { typeof(bool) }).Invoke(null, new object[] { false });
            // A failed revival test must not make ads available in an unrelated run.
            GameType("YandexGameBridge").GetField("TestVideo", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, null);
            // A failed developer scenario must not change the save root of any later test.
            GameType("DeveloperMode").GetMethod("EndSession", BindingFlags.Static | BindingFlags.NonPublic |
                BindingFlags.Public).Invoke(null, null);
            Time.timeScale = _speed;
            UnityEngine.Random.state = _random;
            Environment.SetEnvironmentVariable("VIKING_TEST_PROFILE", _previousProfile);
            foreach (string type in new[] { "AchievementsManager", "BootStrap" })
            {
                var old = Find(type);
                if (old)
                {
                    UnityEngine.Object.Destroy(old.gameObject);
                }
            }
            yield return null;
            DeleteTestFiles(Path.Combine(_profile, "Developer"));
            DeleteTestFiles(_profile);
        }

        private static void DeleteTestFiles(string directory)
        {
            if (!Directory.Exists(directory) || (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
            {
                return;
            }
            foreach (string file in new[] { "gameInfo", "achievements", "achievementsOpen", "rewards" })
            {
                File.Delete(Path.Combine(directory, file + ".json"));
            }
            if (!Directory.EnumerateFileSystemEntries(directory).Any())
            {
                Directory.Delete(directory);
            }
        }

        private static IEnumerator Until(Func<bool> ready, string condition)
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!ready())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, condition);
                yield return null;
            }
            yield return null;
        }

        private static IEnumerator Loaded(string name)
        {
            yield return Until(() => SceneManager.GetActiveScene().name == name && !GameObject.Find("LoadingScreen"),
                "Loading " + name);
            yield return null;
        }

        private static void Click(string path)
        {
            var obj = GameObject.Find(path);
            Assert.IsNotNull(obj, path);
            var button = obj.GetComponent<Button>();
            Assert.IsTrue(button && button.IsInteractable(), path);
            button.onClick.Invoke();
        }

        private static IEnumerator Snapshot(string name, int width = 1280, int height = 720)
        {
            var folder = Environment.GetEnvironmentVariable("VIKING_TEST_IMAGES");
            if (string.IsNullOrEmpty(folder))
            {
                yield break;
            }
            // A fresh deal starts with invisible cards. Let the last banner land before a layout capture.
            if (Time.timeScale > 0 && CanPress("InspectBoard") &&
                RewardButtons().Any(card => card.transform.Find("Visual").GetComponent<CanvasGroup>().alpha < 1))
            {
                yield return new WaitForSeconds(1.65f);
            }
            yield return null;
            Canvas.ForceUpdateCanvases();
            var camera = Camera.main;
            var old = camera.targetTexture;
            var previous = RenderTexture.active;
            var buffer = RenderTexture.GetTemporary(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            camera.targetTexture = buffer;
            yield return null;
            RenderTexture.active = buffer;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            camera.targetTexture = old;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(buffer);
            UnityEngine.Object.Destroy(texture);
        }

        private static IEnumerator AfterThirdFloor()
        {
            yield return Until(() => Find("RewardCard"), "third-floor rewards before the throw unlock");
            Assert.IsNull(GameObject.Find("Guide-AxeThrow"));
        }

        private static IEnumerator Ready()
        {
            bool HasControl() => (bool)Read(Hero, "CanAction") && !(bool)Read(Hero, "IsBusy");
            yield return Until(() => HasControl() || CanPress("GuideContinue") || GameObject.Find("Guide-Armor") ||
                CanPress("OpenLock") || GameObject.Find("Guide-AxeThrow") || CanPress("EncounterOK"), "player control or guide");
            var manager = Find("MSManager");
            bool Entering() => manager && Read(manager, "_changingFloor") is true;
            bool entering = Entering();
            yield return ReadDiscoveries();
            if (entering)
            {
                yield return Until(() => GameObject.Find("Guide-AxeThrow") ||
                    !Entering(), "finish entering floor");
                if (GameObject.Find("Guide-AxeThrow")) yield return Lesson("AxeThrow");
                yield return Until(() => !Entering(), "end floor transition");
            }
            var guidance = Find("RunGuidance");
            if (guidance && ((bool)Read(guidance, "_pendingPath") || GameObject.Find("GuideContinue")))
            {
                yield return ConfirmGuide();
            }
            yield return ReadEncounters();
            if (GameObject.Find("Guide-Armor"))
            {
                yield return Lesson("Armor");
            }
        }

        private static IEnumerator ConfirmGuide()
        {
            yield return Until(() => CanPress("GuideContinue"), "class illustration");
            Assert.IsNull(GameObject.Find("GuideOK"));
            Click("GuideContinue");
            Assert.AreEqual(true, Read(Presenter, "ReadingStory"));
            Assert.AreEqual(false, Read(Hero, "CanAction"));
            Click("GuideOK");
            yield return Until(() => !GameObject.Find("GuideOK"), "class card closed");
            yield return ReadEncounters();
            if (GameObject.Find("Guide-Armor"))
            {
                yield return Lesson("Armor");
            }
            yield return Until(() => (bool)Read(Hero, "CanAction"), "player control after guides");
        }

        private static IEnumerator Lesson(string name)
        {
            yield return Until(() => CanPress("LessonOK"), name);
            Assert.IsNotNull(GameObject.Find("Guide-" + name));
            Assert.AreEqual(true, Read(Presenter, "ReadingStory"));
            Assert.AreEqual(false, Read(Hero, "CanAction"));
            yield return new WaitForSeconds(.45f);
            if (name == "Reward")
            {
                StringAssert.Contains("до конца вылазки", TalentLabel(GameObject.Find("Guide-Reward/Lesson").transform, "FirstTalentLesson"));
            }
            if (name is "Tasks" or "Reward")
            {
                var frame = GameObject.Find("Guide-" + name + "/FocusFrame").GetComponent<Graphic>();
                Assert.IsTrue(frame.isActiveAndEnabled);
                Assert.IsFalse(frame.raycastTarget);
                Assert.Greater(frame.rectTransform.rect.width, 200);
            }
            if (name == "EnemyHealth")
            {
                var strip = GameObject.Find("Guide-EnemyHealth/NewInAlmanac");
                Assert.IsNotNull(strip);
                Assert.AreEqual(1f, strip.GetComponent<RectTransform>().anchorMax.y);
            }
            if (name is "EnemyHealth" or "EnemyDamage")
            {
                var stat = GameObject.Find("Guide-" + name + "/Lesson/Rank 1").transform;
                Assert.AreEqual(Read(Enemies[0], "XP").ToString(), Read(stat.Find("Health").GetComponent("TextMeshProUGUI"), "text"));
                Assert.AreEqual(Read(Enemies[0], "Damage").ToString(), Read(stat.Find("Damage").GetComponent("TextMeshProUGUI"), "text"));
                bool damage = name == "EnemyDamage";
                var focus = Find("TutorSpotlight");
                Assert.AreSame(((Component)Enemies[0]).transform.Find("Enemy badge/Rank 1"), Read(focus, "_stat"));
                Assert.AreEqual(damage, (float)Read(focus, "_pointerSide") > 0);
                Assert.AreEqual(damage, ((RectTransform)stat.Find("Dim")).anchorMin.x < .5f);
                var cell = Cell(Hero);
                Tap(cell);
                Assert.AreSame(cell, Cell(Hero));
                Assert.AreEqual(false, Read(Hero, "CanAction"));
                var guide = GameObject.Find("Guide-" + name);
                var button = GameObject.Find("LessonOK").GetComponent<Button>();
                var pointerData = new PointerEventData(EventSystem.current);
                button.OnPointerDown(pointerData);
                ExecuteEvents.ExecuteHierarchy(guide, pointerData, ExecuteEvents.pointerUpHandler);
                button.OnPointerUp(pointerData);
                ExecuteEvents.ExecuteHierarchy(guide, pointerData, ExecuteEvents.pointerClickHandler);
                Assert.IsTrue(button.IsInteractable());
            }
            if (name == "Reward")
            {
                var outline = GameObject.Find("Guide-Reward/FocusFrame").GetComponent<RectTransform>();
                var grid = GameObject.Find("Canvas/RewardsPanel/Grid").transform;
                foreach (Transform card in grid)
                {
                    if (!card.gameObject.activeInHierarchy) continue;
                    var seal = (RectTransform)card.Find("Visual/TalentLabel");
                    var corners = new Vector3[4];
                    seal.GetWorldCorners(corners);
                    Assert.Less(outline.InverseTransformPoint(corners[1]).y, outline.rect.yMax - 10);
                }
            }
            yield return Snapshot("lesson-" + name);
            Click("LessonOK");
            if (name == "EnemyHealth")
            {
                yield return Until(() => GameObject.Find("Guide-EnemyDamage"), "follow-up damage guide");
                Assert.AreEqual(true, Read(Presenter, "ReadingStory"));
                Assert.AreEqual(false, Read(Hero, "CanAction"));
                yield break;
            }
            yield return Until(() => !GameObject.Find("LessonOK"), name + " closed");
            if (name == "Tasks") Assert.IsNull(GameObject.Find("Guide-Danger"));
            if (name == "Danger" && (GameObject.Find("EncounterOK") || GameObject.Find("Guide-Armor"))) yield break;
            if (name == "AxeThrow" && GameObject.Find("EncounterOK"))
            {
                // The first tank on floor four introduces itself immediately after the throw lesson.
                Assert.IsNull(GameObject.Find("Guide-AxeThrow"));
                Assert.AreEqual(false, Read(Hero, "CanAction"));
            }
            else Assert.AreEqual(false, Read(Presenter, "ReadingStory"));
        }

        private static IEnumerator CheckStairSignal()
        {
            var stairs = Find("Stair").transform;
            var pulse = stairs.Find("Exit pulse").GetComponent<SpriteRenderer>();
            var arrow = stairs.Find("Exit arrow").GetComponent<SpriteRenderer>();
            var position = stairs.position;
            Assert.IsEmpty(arrow.GetComponents<Collider2D>());
            Assert.IsEmpty(pulse.GetComponents<Collider2D>());
            var glow = pulse.color.a;
            var y = arrow.transform.localPosition.y;
            yield return Until(() => Mathf.Abs(glow - pulse.color.a) > .01f &&
                !Mathf.Approximately(y, arrow.transform.localPosition.y), "animated stair marker");
            Assert.AreEqual(position, stairs.position, "the exit stays on its tile");
        }

        private static IEnumerator WalkTo(object goal, bool stopAdjacent = false)
        {
            for (int step = 0; step < 15; step++)
            {
                var current = Cell(Hero);
                if (current == goal || stopAdjacent && HexDistance(current, goal) == 1)
                {
                    yield break;
                }
                Tap(current);
                var neighbours = (IList)Read(Presenter, "GreenCells");
                Assert.IsNotEmpty(neighbours);
                var best = neighbours.Cast<Component>().OrderBy(c =>
                    Vector3.Distance(c.transform.position, ((Component)goal).transform.position)).First();
                Tap(best);
                yield return Ready();
                Assert.AreSame(best, Cell(Hero));
            }
            Assert.Fail("Unreachable destination");
        }

        private static IEnumerator Story(string beat, string text, string shot, bool advance = true)
        {
            var presenter = Find("StepMenager");
            var tutor = Find("TutorManager");
            yield return Until(() => Read(tutor, "_beat").ToString() == beat &&
                (bool)Read(presenter, "IsSettled"), "story " + beat);
            var panel = (RectTransform)presenter.transform;
            Assert.AreEqual(.5f, (panel.anchorMin.x + panel.anchorMax.x) * .5f, .001f);
            Assert.Less(panel.anchorMax.x - panel.anchorMin.x, .5f);
            foreach (string field in new[] { "_text1", "_action" })
            {
                Assert.AreEqual(false, Read(Read(presenter, field), "isTextOverflowing"), beat + " " + field);
            }
            string caption = Read(Read(presenter, "_text1"), "text") + " " + Read(Read(presenter, "_action"), "text");
            StringAssert.Contains(text, caption);
            Assert.AreEqual(advance, CanPress("ContinueStory"));
            Assert.AreEqual(advance, Read(Presenter, "ReadingStory"));
            bool health = beat is "Health" or "Danger" or "Turns" or "Approach" or "Strike" or "Victory" or "Leave";
            Assert.AreEqual(health ? 1f : 0f, GameObject.Find("Canvas/Health").GetComponent<CanvasGroup>().alpha, .001f);
            var spotlight = Find("TutorSpotlight");
            if (advance)
            {
                yield return Until(() => (float)Read(spotlight, "_opacity") > .8f, "background dimmed");
                Assert.IsTrue(spotlight.GetComponent<Image>().raycastTarget);
            }
            yield return Snapshot(shot);
            if (advance)
            {
                Click("ContinueStory");
            }
        }

        [UnityTest]
        public IEnumerator PathCardIsRememberedAndBothPortraitAndNameReopenIt()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            yield return DescendWithoutCards();
            yield return DescendWithoutCards();
            yield return DescendWithoutCards();
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var bus = GameType("BootStrap").GetField("EventBus").GetValue(null);
            var next = GameType("NextLevel");
            bus.GetType().GetMethod("Raise").MakeGenericMethod(next)
                .Invoke(bus, new[] { Activator.CreateInstance(next) });
            yield return Until(() => CanPress("OpenLock") || CanPress("GuideContinue"), "discoveries on floor five");
            yield return ReadDiscoveries();
            yield return Until(() => CanPress("GuideContinue"), "Guardian guide after choice");
            Assert.AreEqual("Страж", Read(GameObject.Find("GuideTitle").GetComponent("TextMeshProUGUI"), "text"));
            Assert.IsNotNull(GameObject.Find("Guide-Guardian"));
            Assert.IsNotNull(GameObject.Find("Armor"));
            yield return Snapshot("first-guardian");
            var fighter = GameObject.Find("Fighter").GetComponent<Image>();
            yield return Until(() => fighter.sprite.vertices.Length > 4, "left arm after the block");
            Assert.AreEqual("Paths", fighter.sprite.texture.name);
            Assert.IsTrue(fighter.useSpriteMesh);
            yield return Snapshot("guide-guardian-after-block");
            Tap(Cell(Hero));
            Assert.AreEqual(false, Read(Hero, "CanAction"));
            yield return ConfirmGuide();

            var loaded = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            Assert.AreEqual(true, Call(loaded, "HasRead", "Guardian"));
            Assert.AreEqual(false, Call(loaded, "HasRead", "Thrower"));
            Call(Find("MSManager"), "ExitInMenu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(5, Read(Find("MSManager"), "Floor"));
            Assert.AreEqual("Guardian", Read(Read(Hero, "Build"), "Path").ToString());
            yield return ReadDiscoveries();
            yield return ReadEncounters();
            Assert.IsNull(GameObject.Find("Guide-Guardian"));
            Assert.AreEqual(true, Read(Hero, "CanAction"));
            foreach (string button in new[] { "Canvas/Health/Hero", "ClassName" })
            {
                Click(button);
                Assert.IsNotNull(GameObject.Find("Guide-Guardian"));
                yield return ConfirmGuide();
            }
            Call(Find("AchievementsManager"), "ResetProgress");
            loaded = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            Assert.AreEqual(false, Call(loaded, "HasRead", "Guardian"));
            Assert.AreEqual(false, Call(loaded, "HasRead", "SkipBasics"));
        }

        [UnityTest]
        public IEnumerator SoundtrackPersistsWhenTheTutorialIsSkipped()
        {
            using var audio = new AudibleSession();
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var sources = Find("MusicManager").GetComponents<AudioSource>().Where(s => s.clip).ToArray();
            Assert.AreEqual(34, sources.Length);
            var music = PlayingTheme("Runelight");
            Assert.Greater(music.clip.length, 59f);
            Assert.IsTrue(music.isPlaying);
            CollectionAssert.IsSubsetOf(new[] { "Step", "Bones", "Crumble", "Arrow", "LockClick", "LockAppear",
                "Unlock", "Button", "Hurt", "Heal", "Magic", "Rattle", "Break", "Pickup", "AxeCast",
                "HeroFall", "DefeatSong", "ShieldDrop", "AxeFound", "BuildHammer",
                "RewardFocus", "RewardChosen", "BossCry", "BossFall", "BossStep", "Depart",
                "ShieldBlock", "ExtraAction", "BossArmor", "WardBreak", "BossPain" },
                sources.Select(s => s.clip.name).ToArray());
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            yield return Until(() => CanPress("ContinueStory"), "opening line");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreSame(music, PlayingTheme("Runelight"));
            Assert.GreaterOrEqual(LastSoundFrame("Depart"), 0);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            Assert.AreEqual("Trainees2", Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite.name);
            Assert.AreEqual("TraineesPortraits2", GameObject.Find("Canvas/Health/Hero").GetComponent<Image>().sprite.name);
            yield return Snapshot("guardian");
        }

        [UnityTest]
        public IEnumerator NewVikingClearsTutorialAndFirstFloorThenSelectsArcher()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            yield return Snapshot("menu");
            Click("Canvas/Buttons/Settings");
            yield return Snapshot("settings");
            Click("Canvas/Panel/BG/Close/Button");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Assert.AreEqual("PlayerViking", Hero.GetType().Name);
            Assert.IsFalse(CanPress("Step"));
            Assert.IsNull(GameObject.Find("Meele attack"));
            Assert.IsNull(Find("QuestPanel"));
            yield return Story("Wake", "А кто я?", "training");
            Tap(Cell(Hero));
            Assert.IsEmpty((IList)Read(Presenter, "GreenCells"));
            yield return Story("Axe", "топор", "tutorial-axe");
            yield return Story("Walk", "на точки по пути к топору", "tutorial-walk", false);
            Assert.IsTrue(CanPress("Step"));
            yield return WalkTo(Call(Map, "GetCellWithXY", 3, 1));
            yield return WalkTo(Call(Map, "GetCellWithXY", 3, 2));
            Assert.AreEqual("Walk", Read(Find("TutorManager"), "_beat").ToString());
            Assert.IsEmpty(Enemies);
            yield return WalkTo(Call(Map, "GetCellWithXY", 3, 3));
            var music = Find("MusicManager");
            var played = (IDictionary)Read(music, "_lastFrames");
            bool sound = (float)Read(music, "_volume") > 0 && !AudioListener.pause;
            if (sound)
            {
                Assert.IsTrue(played.Contains("AxeFound"));
                Assert.IsFalse(played.Contains("Rattle"));
            }
            Assert.IsEmpty(Enemies);
            yield return Story("Found", "Нужно найти выход отсюда", "tutorial-axe-found");
            if (sound)
            {
                Assert.Greater((int)played["Rattle"], (int)played["AxeFound"]);
            }
            yield return Story("Skeleton", "Скелет", "tutorial-enemy");
            Assert.AreEqual(1, Enemies.Count);
            var enemy = Enemies[0];
            var previous = Cell(enemy);
            yield return Story("Health", "здоровье", "tutorial-health");
            yield return Story("Danger", "проиграешь", "tutorial-risk");
            yield return Story("Turns", "по очереди", "tutorial-turns");
            yield return Story("Approach", "Шагни", "tutorial-approach", false);
            Assert.AreSame(previous, Cell(enemy));
            for (int i = 0; i < 4 && !GameObject.Find("Meele attack"); i++)
            {
                Tap(Cell(Hero));
                var moves = ((IList)Read(Presenter, "GreenCells")).Cast<Component>();
                Tap(moves.OrderBy(c => Vector3.Distance(c.transform.position, ((Component)enemy).transform.position)).First());
                yield return Ready();
            }
            yield return Story("Strike", "Удар", "tutorial-attack", false);
            Click("Meele attack");
            var formerTarget = (Component)Cell(enemy);
            float speed = Time.timeScale;
            Time.timeScale = 1;
            Tap(formerTarget);
            yield return Until(() => formerTarget.transform.Find("Death burst"), "skeleton breaks apart");
            var burst = formerTarget.transform.Find("Death burst");
            Assert.IsTrue((bool)Read(Hero, "IsBusy"), "death starts before the hero returns");
            Assert.Greater(Vector3.Distance(Hero.transform.position, ((Component)Cell(Hero)).transform.position), .01f);
            Assert.IsEmpty(burst.GetComponentsInChildren<Collider2D>());
            Assert.IsFalse(((Component)enemy).transform.Find("Saga").GetComponent<SpriteRenderer>().enabled);
            yield return new WaitForSeconds(.1f);
            Time.timeScale = 0;
            yield return Snapshot("skeleton");
            Time.timeScale = speed;
            yield return Until(() => !burst && formerTarget.transform.Find("Fallen bone"), "one fallen bone");
            yield return Ready();
            Assert.IsEmpty(Enemies);
            // The owner edits the closing lines in the text workbook.
            string Line(string key) => (string)GameType("DataBook").GetMethod("Text")
                .Invoke(null, new object[] { key, null });
            string victory = Line("TutorManager.21") + " " + Line("TutorManager.22");
            Assert.IsNotEmpty(victory.Trim());
            yield return Story("Victory", victory, "tutorial-goal");
            yield return Story("Leave", "Шагни на лестницу", "tutorial-exit", false);
            Tap(Cell(Hero));
            Assert.Contains(formerTarget, (IList)Read(Presenter, "GreenCells"));
            var marker = formerTarget.transform.Find("Step marker");
            Assert.IsTrue(marker && marker.GetComponent<SpriteRenderer>().enabled,
                "The defeated enemy's cell should be shown as walkable.");
            yield return Snapshot("tutorial-free");
            var exit = ((int, int))Read(Model, "StairPosition");
            var stairs = Call(Map, "GetCellWithXY", exit.Item1, exit.Item2);
            yield return CheckStairSignal();
            Assert.AreNotSame(stairs, Cell(Hero));
            Assert.IsFalse(((IList)Read(Presenter, "GreenCells")).Contains(stairs));
            var origin = Cell(Hero);
            Tap(stairs);
            yield return null;
            Assert.AreSame(origin, Cell(Hero));
            Assert.AreEqual("TutorScene", SceneManager.GetActiveScene().name);
            Assert.Contains(formerTarget, (IList)Read(Presenter, "GreenCells"));
            Tap(formerTarget);
            yield return Ready();
            Assert.AreSame(formerTarget, Cell(Hero));
            yield return WalkTo(stairs, stopAdjacent: true);
            Tap(Cell(Hero));
            Assert.Contains(stairs, (IList)Read(Presenter, "GreenCells"));
            Tap(stairs);
            yield return Loaded("SampleScene");
            Assert.AreEqual(false, GameType("MSManager").GetField("MapHollow").GetValue(null));
            yield return Lesson("EnemyHealth");
            yield return Lesson("EnemyDamage");
            yield return Ready();
            Assert.AreEqual(88, (int)Read(Map, "Size"));
            Assert.IsNull(GameObject.Find("RangeAttack"));
            Assert.IsNull(GameObject.Find("SkipCycle"));
            Assert.AreEqual(3, Read(Hero, "XP"));
            Tap(Cell(Hero));
            Assert.IsNull(GameObject.Find("Status"));
            Assert.IsNotNull(Find("QuestPanel"));
            Assert.IsNull(GameObject.Find("Goals"));
            yield return Snapshot("floor1");
            enemy = Enemies[0];
            for (int i = 0; i < 6; i++)
            {
                Click("Meele attack");
                if (((IList)Read(Presenter, "GreenCells")).Contains(Cell(enemy)))
                {
                    Tap(Cell(enemy));
                    yield return Ready();
                    break;
                }
                Tap(Cell(Hero));
                var moves = ((IList)Read(Presenter, "GreenCells")).Cast<Component>();
                Tap(moves.OrderBy(c => Vector3.Distance(c.transform.position, ((Component)enemy).transform.position)).First());
                yield return Ready();
            }
            Assert.IsEmpty(Enemies);
            Assert.IsNotNull(GameObject.Find("SkipCycle"));
            exit = ((int, int))Read(Model, "StairPosition");
            yield return Until(() => CanPress("LessonOK"), "first stair");
            Tap(Call(Map, "GetCellWithXY", exit.Item1, exit.Item2));
            Assert.IsNull(Find("RewardCard"));
            yield return Lesson("Exit");
            yield return CheckStairSignal();
            yield return Snapshot("stair-lit");
            Tap(Call(Map, "GetCellWithXY", exit.Item1, exit.Item2));
            yield return Lesson("Reward");
            var grid = GameObject.Find("Canvas/RewardsPanel/Grid");
            var cards = DrawContaining(1, "ward", "dash", "strike");
            CollectionAssert.AreEquivalent(new[] { "ЗАЩИТА", "ЛОВКОСТЬ", "УРОН" }, cards.Select(card =>
                Read(card.transform.Find("Visual/Category").GetComponent("TextMeshProUGUI"), "text")));
            var choice = TreeCard("dash");
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(choice.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            var border = choice.transform.Find("Visual/FocusFrame").GetComponent<Graphic>();
            Assert.IsTrue(border.enabled);
            Assert.IsTrue(choice.transform.Find("Visual/Sparks").GetComponent<Graphic>().enabled);
            Assert.AreEqual("Header", grid.transform.parent.Find("Heading").GetComponent<Image>().sprite.name);
            Assert.IsTrue(cards.All(button => button.transform.Find("Visual/Cloth").GetComponent<Image>().sprite.name == "Flag_grey"));
            Assert.AreEqual(3, cards.Select(button =>
                ((Image)Read(button.GetComponent(GameType("RewardCard")), "_image")).sprite).Distinct().Count());
            Assert.IsFalse(border.raycastTarget);
            Assert.AreEqual(Selectable.Transition.None, choice.transition);
            var background = grid.transform.parent.Find("BG").gameObject;
            ExecuteEvents.Execute(choice.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(background, pointer, ExecuteEvents.pointerUpHandler);
            choice.OnPointerUp(pointer);
            ExecuteEvents.ExecuteHierarchy(background, pointer, ExecuteEvents.pointerClickHandler);
            Assert.IsTrue(grid.activeInHierarchy);
            yield return Snapshot("rewards");
            ExecuteEvents.Execute(choice.gameObject, pointer, ExecuteEvents.pointerExitHandler);
            Assert.IsFalse(border.enabled);
            choice.onClick.Invoke();
            choice.onClick.Invoke();
            yield return Lesson("Tasks");
            yield return Ready();
            Assert.AreEqual(3, GameObject.Find("Goals").transform.Cast<Transform>()
                .Count(child => child.Find("Objective") && child.gameObject.activeSelf));
            Assert.AreEqual(2, Read(Find("MSManager"), "_stage"));
            Assert.AreEqual(2, Enemies.Count);
            foreach (Transform row in GameObject.Find("Goals").transform)
            {
                if (!row.Find("Objective")) continue;
                Assert.AreEqual(new Vector2(302, 203), ((RectTransform)row).sizeDelta);
                Assert.IsTrue(row.Find("quest_card-face").GetComponent<Image>().sprite);
                Assert.IsTrue(row.Find("Unlock").GetComponent<Image>().sprite);
                foreach (string field in new[] { "Objective", "Count", "Prize" })
                {
                    var label = row.Find(field).GetComponent("TextMeshProUGUI");
                    Assert.IsNotEmpty((string)Read(label, "text"));
                    Assert.AreEqual(false, Read(label, "isTextOverflowing"));
                }
            }
            yield return Snapshot("floor2");

            var progress = Find("AchievementsManager");
            Call(progress, "AddProgress", "Stage5", 1f);
            Call(progress, "AddProgress", "Kill10Range", 10f);
            Assert.AreEqual(false, Call(progress, "CheckReward", "PlayerArcher"));
            Rescue(1);
            Assert.AreEqual(true, Call(progress, "CheckReward", "PlayerArcher"));
            yield return ReadDiscoveries("Бездна", "Новый враг");
            // Class selection is for a new run. Returning to the menu alone resumes the Viking.
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            Call(profile, "MarkRead", "HubTour");
            Call(profile, "MarkRead", "ShopLesson");
            Call(Find("MSManager"), "ReloadLevel");
            yield return Until(() => CanPress("VisitHub"), "restart tally");
            Click("VisitHub");
            yield return Loaded("Menu");
            yield return Until(() => CanPress("HubBack"), "restart in the unlocked hub");
            Click("HubBack");
            yield return null;
            Click("Canvas/Buttons/Start");
            yield return Snapshot("select");
            Click("Canvas/SelectPlayerPanel/BG/Buttons/Right");
            yield return Snapshot("archer-card");
            Click("Canvas/SelectPlayerPanel/BG/Cards/Archer/Play");
            yield return Loaded("SampleScene");
            Assert.AreEqual("PlayerArcher", Hero.GetType().Name);
            yield return ConfirmGuide();
            Assert.IsNull(GameObject.Find("Goals"));
            Assert.AreEqual(4, Read(Hero, "XP"));
            Assert.IsNull(GameObject.Find("Meele attack"));
            Click("SkipCycle");
            yield return Ready();
            Click("RangeAttack");
            yield return Snapshot("archer");
            Tap(Cell(Enemies[0]));
            yield return Ready();
            Assert.AreEqual(4, Read(Read(Hero, "Build"), "Arrows"));
            Assert.IsEmpty(Enemies);
        }
    }
}
#endif

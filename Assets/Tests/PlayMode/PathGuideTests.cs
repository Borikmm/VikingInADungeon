#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator EveryGuideShowsItsFighterAndClosesOnlyOnce()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var canvas = GameObject.Find("Canvas").transform;
            // Keep the prefabs out of the game loop while previewing each separate build.
            var previews = new GameObject("Preview heroes");
            previews.SetActive(false);
            var variants = new[]
            {
                ("PlayerViking", "None", "Викинг", "Cast0"),
                ("PlayerViking", "Berserker", "Берсерк", "Paths0"),
                ("PlayerViking", "Guardian", "Страж", "Paths1"),
                ("PlayerViking", "Thrower", "Метатель", "Paths2"),
                ("PlayerArcher", "None", "Лучник", "Cast1"),
                ("PlayerArcher", "Sniper", "Снайпер", "Cast1"),
                ("PlayerArcher", "Scout", "Следопыт", "Cast1")
            };
            foreach (var (type, path, title, sprite) in variants)
            {
                var prefab = Resources.Load<GameObject>("Prefubs/MainScene/Entitys/Player/" + type);
                var player = UnityEngine.Object.Instantiate(prefab, previews.transform).GetComponent(GameType(type));
                Call(Read(player, "Build"), "Choose", Enum.Parse(GameType("HeroPath"), path));
                var layer = new GameObject("Preview", typeof(RectTransform));
                layer.transform.SetParent(canvas, false);
                var guide = layer.AddComponent(GameType("PathGuide"));
                float speed = Time.timeScale;
                if (path == "Thrower")
                {
                    Time.timeScale = 1;
                }
                int accepted = 0;
                Call(guide, "Show", player, (Action)(() => accepted++));
                Assert.IsTrue(layer.GetComponent<Image>().raycastTarget);
                Assert.IsNull(layer.GetComponent<Button>());
                yield return Until(() => CanPress("GuideContinue"), title);
                Assert.IsNull(GameObject.Find("GuideOK"));
                Assert.AreEqual("Дальше", GuideLabel(GameObject.Find("GuideContinue")));
                var card = layer.transform.Find("GuideCard");
                var image = card.Find("Example/Fighter").GetComponent<Image>();
                Assert.AreEqual(sprite, image.sprite.name, title);
                foreach (string line in new[] { "GuideTitle", "Action", "Effect", "Tip" })
                {
                    var text = card.Find(line).GetComponents<MonoBehaviour>()
                        .Single(component => component.GetType().Name == "TextMeshProUGUI");
                    Assert.IsFalse((bool)Read(text, "isTextOverflowing"), title + " " + line);
                    if (line == "GuideTitle")
                    {
                        Assert.AreEqual(title, Read(text, "text"));
                    }
                    if (path == "Thrower")
                    {
                        StringAssert.DoesNotContain("5-м", (string)Read(text, "text"));
                    }
                }
                if (path == "Guardian")
                {
                    var shield = card.Find("Example/Block").GetComponent<Image>();
                    Assert.IsTrue(shield.useSpriteMesh);
                    Assert.AreSame(GameType("GuardianShield").GetProperty("Icon").GetValue(null), shield.sprite);
                }
                if (path == "Thrower")
                {
                    yield return CheckThrowReplay(card.Find("Example"));
                    Time.timeScale = speed;
                }
                else
                {
                    yield return Snapshot("guide-" + (path == "None" ? type : path));
                }
                Click("GuideNext");
                Assert.IsNull(GameObject.Find("GuideContinue"));
                Assert.IsFalse(CanPress("GuideNext"));
                var button = card.Find("GuideOK").GetComponent<Button>();
                Assert.AreEqual("Понятно", GuideLabel(button.gameObject));
                // Release outside the button, then click the shade itself.
                var pointer = new PointerEventData(EventSystem.current);
                button.OnPointerDown(pointer);
                ExecuteEvents.ExecuteHierarchy(layer, pointer, ExecuteEvents.pointerUpHandler);
                button.OnPointerUp(pointer);
                ExecuteEvents.ExecuteHierarchy(layer, pointer, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.ExecuteHierarchy(layer, pointer, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.ExecuteHierarchy(layer, pointer, ExecuteEvents.pointerClickHandler);
                Assert.IsTrue(button.IsInteractable(), title);
                Assert.AreEqual(0, accepted, title);
                button.onClick.Invoke();
                button.onClick.Invoke();
                yield return Until(() => accepted > 0, "guide closed");
                Assert.AreEqual(1, accepted);
                UnityEngine.Object.Destroy(layer);
                yield return null;
            }
            UnityEngine.Object.Destroy(previews);
        }

        private static string GuideLabel(GameObject button) =>
            (string)Read(button.GetComponentsInChildren<MonoBehaviour>()
                .Single(component => component.GetType().Name == "TextMeshProUGUI"), "text");

        private static IEnumerator CheckThrowReplay(Transform board)
        {
            var axe = (RectTransform)board.Find("ThrownAxe");
            var target = (RectTransform)board.Find("Target");
            var flash = board.Find("Flash");
            var skull = (RectTransform)board.Find("Skull");
            var bone = (RectTransform)board.Find("Bone");
            var wait = board.Find("Wait");
            int views = board.childCount;
            Vector2 start = axe.anchoredPosition;
            Vector2 enemy = target.anchoredPosition;
            Assert.Less(start.x, -100);
            Assert.IsEmpty(board.GetComponentsInChildren<Button>());
            yield return Capture("ready", () => target.localScale.x == 1);
            yield return Capture("flight", () => Mathf.Abs(axe.anchoredPosition.x) < 46);
            Assert.Greater(axe.anchoredPosition.y, enemy.y);
            yield return Capture("hit", () => flash.localScale.x > .8f);
            Assert.Less(Vector2.Distance(axe.anchoredPosition, enemy), 50);
            yield return Capture("bones", () => skull.anchoredPosition.x > enemy.x + 37 && skull.localScale.x > .9f);
            Assert.Less(target.localScale.x, .01f);
            Assert.Greater(Vector2.Distance(skull.anchoredPosition, bone.anchoredPosition), 40);
            yield return Capture("wait", () => wait.localScale.x > .99f);
            Assert.Less(target.localScale.x, .01f);
            Assert.Greater(bone.localScale.x, .99f);
            yield return Capture("return", () => Mathf.Abs(axe.anchoredPosition.x) < 46);
            Assert.Less(target.localScale.x, .01f);
            yield return Until(() => target.localScale.x > .99f, "the example starts over");
            Assert.Less(Vector2.Distance(start, axe.anchoredPosition), .1f);
            Assert.AreEqual(views, board.childCount);

            IEnumerator Capture(string phase, Func<bool> ready)
            {
                float deadline = Time.realtimeSinceStartup + 6;
                while (!ready())
                {
                    Assert.Less(Time.realtimeSinceStartup, deadline, phase);
                    yield return null;
                }
                Time.timeScale = 0;
                Vector2 paused = axe.anchoredPosition;
                yield return null;
                yield return Snapshot(phase == "flight" ? "guide-Thrower" : "guide-Thrower-" + phase);
                Assert.AreEqual(paused, axe.anchoredPosition);
                Time.timeScale = 1;
            }
        }
    }
}
#endif

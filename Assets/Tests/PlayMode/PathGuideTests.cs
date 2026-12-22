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
                int accepted = 0;
                Call(guide, "Show", player, (Action)(() => accepted++));
                Assert.IsTrue(layer.GetComponent<Image>().raycastTarget);
                Assert.IsNull(layer.GetComponent<Button>());
                yield return Until(() => CanPress("GuideOK"), title);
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
                }
                yield return Snapshot("guide-" + (path == "None" ? type : path));
                var button = card.Find("GuideOK").GetComponent<Button>();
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
    }
}
#endif

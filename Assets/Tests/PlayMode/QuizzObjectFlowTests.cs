#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator QuizzRewardUsesExcelAndPreservesOverridesBeforeActivation()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Arhives");
            yield return null;
            var manager = Find("QuizzManager");
            Assert.IsNotNull(manager);
            var prefab = Resources.Load<GameObject>("Prefubs/MainScene/Archevements/RewardPrefub");
            var book = GameType("DataBook").GetMethod("Text");
            string Text(string key) => (string)book.Invoke(null, new object[] { key, null });
            string body = Text("QuizzObject.01");
            string name = Text("QuizzObject.02");
            Assert.IsNotEmpty(body);
            Assert.IsNotEmpty(name);

            for (int mask = 0; mask < 4; mask++)
            {
                var parent = new GameObject("Inactive", typeof(RectTransform));
                parent.transform.SetParent(manager.transform, false);
                parent.SetActive(false);
                var view = Object.Instantiate(prefab, parent.transform);
                view.SetActive(true);
                var reward = view.GetComponent(GameType("QuizzObject"));
                Assert.IsNull(Read(reward, "tooltipText"));
                Assert.IsNull(Read(reward, "tooltipTextName"));
                if ((mask & 1) != 0) Call(reward, "SetText", "До активации");
                if ((mask & 2) != 0) Call(reward, "SetName", "Награда");
                parent.SetActive(true);
                Assert.AreEqual((mask & 1) != 0 ? "До активации" : body, Read(reward, "tooltipText"));
                Assert.AreEqual((mask & 2) != 0 ? "Награда" : name, Read(reward, "tooltipTextName"));
                if (mask == 3)
                {
                    Call(reward, "SetName", "Новый заголовок");
                    var pointer = new PointerEventData(EventSystem.current);
                    ExecuteEvents.Execute(view, pointer, ExecuteEvents.pointerEnterHandler);
                    yield return Until(() => (string)Read(Read(manager, "tooltipText"), "text") == "До активации",
                        "tooltip after hover");
                    Assert.AreEqual("Новый заголовок", Read(Read(manager, "tooltipTextName"), "text"));
                    ExecuteEvents.Execute(view, pointer, ExecuteEvents.pointerExitHandler);
                }
                Object.Destroy(parent);
            }
        }
    }
}
#endif

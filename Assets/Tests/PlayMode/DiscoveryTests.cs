#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static bool CanPress(string name) =>
            GameObject.Find(name) is GameObject item && item.GetComponent<Button>().IsInteractable();

        private static IEnumerator ReadDiscoveries(params string[] expected)
        {
            var progress = Find("AchievementsManager");
            bool Showing() => (bool)Read(progress, "IsRevealing");
            var titles = new List<string>();
            while (Showing())
            {
                yield return Until(() => CanPress("OpenLock"), "a clickable lock");
                Click("OpenLock");
                do
                {
                    Assert.Less(titles.Count, 16, "discovery queue did not drain");
                    yield return Until(() => CanPress("AcceptDiscovery"), "the illustrated tip");
                    var label = GameObject.Find("DiscoveryTitle").GetComponent("TextMeshProUGUI");
                    var title = (string)Read(label, "text");
                    titles.Add(title);
                    var mystery = GameObject.Find("UnknownEnemy");
                    Assert.AreEqual(title == "Новый враг", mystery != null);
                    if (mystery)
                    {
                        Assert.IsFalse(mystery.transform.parent.GetComponent<Image>().enabled);
                    }
                    yield return Snapshot("discovery-" + title);
                    Click("AcceptDiscovery");
                    yield return Until(() => !Showing() || CanPress("OpenLock") || CanPress("AcceptDiscovery"),
                        "open next page or close");
                }
                while (CanPress("AcceptDiscovery"));
            }
            if (expected.Length > 0)
            {
                CollectionAssert.AreEqual(expected, titles);
            }
        }

        [UnityTest]
        public IEnumerator LockInterceptsMapInputAndShowsNewContentOnlyOnce()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            var progress = Find("AchievementsManager");
            Damage(Enemies[0], 500);
            yield return Until(() => CanPress("OpenLock"), "first kill unlock");
            Assert.AreEqual(true, Call(progress, "CheckReward", "SkipCycle"));
            var stairs = ((int, int))Read(Model, "StairPosition");
            var exit = Call(Map, "GetCellWithXY", stairs.Item1, stairs.Item2);
            Tap(exit);
            Assert.IsNull(Find("RewardCard"));
            yield return Snapshot("lock");
            var button = GameObject.Find("OpenLock").GetComponent<Button>();
            var speed = Time.timeScale;
            Time.timeScale = 1;
            button.onClick.Invoke();
            button.onClick.Invoke();
            yield return new WaitForSeconds(.3f);
            Time.timeScale = 0;
            yield return Snapshot("opening");
            Time.timeScale = speed;
            yield return Until(() => CanPress("AcceptDiscovery"), "first tip revealed");
            yield return Snapshot("wait-tip");
            Tap(exit);
            Assert.IsNull(Find("RewardCard"));
            Click("AcceptDiscovery");
            yield return Until(() => !(bool)Read(progress, "IsRevealing"), "lock closed");
            Call(progress, "AddProgress", "FirstBlood", 1f);
            Assert.IsFalse((bool)Read(progress, "IsRevealing"));
            Tap(exit);
            Assert.IsNotNull(Find("RewardCard"));

            Call(Hero, "PlusMaxXP", 7);
            GameObject.Find("Canvas/RewardsPanel/Grid").GetComponentsInChildren<Button>()[1].onClick.Invoke();
            yield return Ready();
            yield return Snapshot("health-full");
            Damage(Hero, 7);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(3, Read(Hero, "XP"));
            yield return Snapshot("health-hit");

            var floor = GameObject.Find("Canvas/Floor");
            Call(progress, "AddProgress", "Kill20", 20f);
            Assert.IsTrue(floor.activeSelf, "Quest alerts leave the floor visible");
            var banner = Find("Notification").transform.Find("Achievement").GetComponent<CanvasGroup>();
            yield return Until(() => banner.alpha > .99f, "counter appears below the floor");
            var health = GameObject.Find("Canvas/Health").GetComponent<RectTransform>();
            var corners = new Vector3[4];
            health.GetWorldCorners(corners);
            float healthEdge = corners[2].x;
            ((RectTransform)banner.transform).GetWorldCorners(corners);
            Assert.Greater(corners[0].x, healthEdge, "counter does not overlap health");
            yield return Snapshot("counter");
            yield return Until(() => floor.activeSelf && banner.alpha == 0, "counter dismissed");
        }
    }
}
#endif

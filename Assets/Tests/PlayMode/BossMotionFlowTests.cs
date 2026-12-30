#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static void CheckRig(Component boss)
        {
            Assert.IsFalse(boss.transform.Find("Saga").GetComponent<SpriteRenderer>().enabled);
            var view = boss.transform.Find("BossRig");
            Assert.IsTrue(view.GetComponent<MeshRenderer>().enabled);
            Assert.Greater(view.GetComponent<MeshFilter>().sharedMesh.vertexCount, 60);
            Assert.IsNull(view.GetComponent<Collider2D>());
        }

        // Pause the live action at a named sample, without replaying it or forcing a combat result.
        private static IEnumerator MotionFrame(Component boss, string clip, float age, string capture, int damage = 0)
        {
            float speed = Time.timeScale;
            Time.timeScale = .5f;
            yield return null;
            var motion = Read(boss, "Motion");
            var task = damage == 0 ? Call(boss, "Action") :
                boss.GetType().GetMethod("GetDamage", new[] { typeof(int) }).Invoke(boss, new object[] { damage });
            float deadline = Time.realtimeSinceStartup + 12;
            while (Read(motion, "_action") as string != clip || (float)Read(motion, "_elapsed") < age)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, clip);
                Assert.AreEqual("Pending", Read(task, "Status").ToString(), clip);
                yield return null;
            }
            Time.timeScale = 0;
            if (clip == "throw")
                Assert.IsTrue(boss.transform.Find("FlyingAxe").GetComponent<MeshRenderer>().enabled);
            if (clip == "rays")
                Assert.IsTrue(boss.transform.Find("Impacts").GetComponent<MeshRenderer>().enabled);
            yield return Snapshot("motion-" + capture);
            Time.timeScale = speed;
            yield return AwaitBoss(task);
        }

        private static IEnumerator HeldMotion(Component actor, string label)
        {
            var motion = Read(actor, "Motion");
            yield return Until(() => (float)Read(motion, "_prepared") > .8f, "Held " + label);
            CheckRig(actor);
            var marks = (IList)Read(motion, "_signals");
            Assert.IsNotEmpty(marks);
            Assert.IsTrue(actor.transform.Find("Danger").GetComponent<MeshRenderer>().enabled);
            yield return Snapshot("motion-" + label);
        }

        [UnityTest]
        public IEnumerator BossMotionGatekeeper()
        {
            yield return LoadBossArena(20);
            var actor = (Component)Enemies[0];
            yield return HurtBoss(actor, 15);
            yield return BossResponse();
            yield return HeldMotion(actor, "shield");
            yield return HurtBoss(actor, 7);
            yield return HurtBoss(actor, 7);
            yield return HurtBoss(actor, 25);
            yield return BossResponse();
            yield return HeldMotion(actor, "fury");
            PlaceForField(RouteCell(2, 3));
            yield return MotionFrame(actor, "fury", .44f, "slam");
            yield return MotionFrame(actor, "throw", .67f, "axe");
            Assert.IsFalse(actor.transform.Find("FlyingAxe").GetComponent<MeshRenderer>().enabled);
        }

        [UnityTest]
        public IEnumerator BossMotionFrost()
        {
            yield return LoadBossArena(50);
            var actor = (Component)Enemies[0];
            Call(Map, "MoveToCell", Cell(actor), RouteCell(5, 3), actor.gameObject);
            PlaceForField(RouteCell(3, 1));
            yield return BossResponse();
            yield return HurtBoss(actor, 45);
            yield return HeldMotion(actor, "ram");
            PlaceForField(RouteCell(3, 2));
            yield return MotionFrame(actor, "ram", .39f, "charge");
            Assert.AreEqual(1, Read(actor, "Armor"));
            Assert.IsFalse((bool)Read(RouteCell(2, 1), "IsBlocked"));
            yield return Snapshot("motion-glacier");
        }

        [UnityTest]
        public IEnumerator BossMotionFire()
        {
            yield return LoadBossArena(100);
            var actor = (Component)Enemies[0];
            CheckRig(actor);
            yield return Snapshot("motion-hall");
            yield return HurtBoss(actor, 120);
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            yield return HeldMotion(actor, "strip");
            PlaceForField(RouteCell(3, 4));
            yield return MotionFrame(actor, "strip", .37f, "flame");
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            yield return HeldMotion(actor, "aim");
            PlaceForField(RouteCell(5, 3));
            yield return MotionFrame(actor, "jump", .31f, "leap");
            yield return BossResponse();
            yield return HeldMotion(actor, "rays");
            PlaceForField(RouteCell(5, 4));
            yield return MotionFrame(actor, "rays", .11f, "beams");
            yield return HeldMotion(actor, "rotate");
            yield return MotionFrame(actor, "phase", .51f, "throne", 147);
            yield return MotionFrame(actor, "split", .78f, "split", 15);
            Assert.AreEqual(2, Enemies.Count);
            var crown = (Component)Enemies[1];
            CheckRig(crown);
            yield return Snapshot("motion-twins");
            yield return HurtBoss(actor, 27);
            yield return Snapshot("motion-crown");
            yield return MotionFrame(crown, "death", 1.03f, "chains", 26);
            Assert.IsEmpty(Enemies);
        }
    }
}
#endif

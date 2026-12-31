#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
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
            Time.timeScale = .35f;
            yield return null;
            var motion = Read(boss, "Motion");
            float start = Time.time;
            var task = damage == 0 ? Call(boss, "Action") :
                boss.GetType().GetMethod("GetDamage", new[] { typeof(int) }).Invoke(boss, new object[] { damage });
            float deadline = Time.realtimeSinceStartup + 12;
            while (Read(motion, "_action") as string != clip || Time.time - start < age)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, clip);
                Assert.AreEqual("Pending", Read(task, "Status").ToString(), clip);
                yield return null;
            }
            Time.timeScale = 0;
            var paused = Read(motion, "_elapsed");
            yield return null;
            Assert.AreEqual(paused, Read(motion, "_elapsed"));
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
            var shot = Call(motion, "Sequence", Read(motion, "_warning"));
            float hold = (float)Read(shot, "Hold") - (float)Read(shot, "Start");
            yield return Until(() => (float)Read(motion, "_prepared") >= hold, "Held " + label);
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
            yield return MotionFrame(actor, "fury", .246f, "slam");
            yield return MotionFrame(actor, "throw", .36f, "axe");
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
            yield return MotionFrame(actor, "ram", .224f, "charge");
            Assert.AreEqual(1, Read(actor, "Armor"));
            Assert.IsFalse((bool)Read(RouteCell(2, 1), "IsBlocked"));
            var plates = actor.transform.Find("Force").GetComponent<MeshFilter>().sharedMesh;
            Assert.Less(plates.bounds.center.y, 0, "Plates must stay below a hero standing behind the Jarl");
            yield return Snapshot("motion-glacier");
        }

        [UnityTest]
        public IEnumerator BossMotionTwoRamsKeepNumbersWithoutDecor()
        {
            const string preference = "DungeonDecor";
            int before = PlayerPrefs.GetInt(preference, -1);
            try
            {
                PlayerPrefs.SetInt(preference, 0);
                yield return LoadBossArena(50);
                var jarl = (Component)Enemies[0];
                Call(Map, "MoveToCell", Cell(jarl), RouteCell(5, 3), jarl.gameObject);
                PlaceForField(RouteCell(5, 2));
                yield return HurtBoss(jarl, 95);
                yield return BossResponse();
                Assert.AreEqual("Ram", NextAttack);
                Assert.AreEqual(1, Read(NextBoss, "Strike"));
                CheckVisibleAttacks();
                PlaceForField(RouteCell(4, 2));
                yield return BossResponse();
                Assert.AreSame(RouteCell(5, 1), Cell(jarl));
                Assert.AreEqual("Ram", NextAttack);
                Assert.AreEqual(2, Read(NextBoss, "Strike"));
                yield return ResumeWarning();
                CheckVisibleAttacks();
                yield return HeldMotion((Component)Enemies[0], "ram-restored");
                PlaceForField(RouteCell(5, 4));
                yield return BossResponse();
                Assert.AreEqual("Start", NextAttack);
                Assert.Greater((int)Read(NextBoss, "Ordinary"), 0);
                CheckVisibleAttacks();
            }
            finally
            {
                if (before < 0) PlayerPrefs.DeleteKey(preference);
                else PlayerPrefs.SetInt(preference, before);
                PlayerPrefs.Save();
            }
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
            yield return MotionFrame(actor, "strip", .216f, "flame");
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            yield return HeldMotion(actor, "aim");
            PlaceForField(RouteCell(5, 3));
            yield return MotionFrame(actor, "jump", .167f, "leap");
            yield return BossResponse();
            yield return HeldMotion(actor, "rays");
            PlaceForField(RouteCell(5, 4));
            yield return MotionFrame(actor, "rays", .059f, "beams");
            yield return HeldMotion(actor, "rotate");
            yield return MotionFrame(actor, "phase", .345f, "throne", 147);
            yield return MotionFrame(actor, "split", .52f, "split", 15);
            Assert.AreEqual(2, Enemies.Count);
            var crown = (Component)Enemies[1];
            CheckRig(crown);
            yield return Snapshot("motion-twins");
            yield return HurtBoss(actor, 27);
            yield return Snapshot("motion-crown");
            yield return MotionFrame(crown, "death", .754f, "chains", 26);
            Assert.IsEmpty(Enemies);
        }

        [UnityTest]
        public IEnumerator BossMotionCancelBeforeImpactThenRepeat()
        {
            yield return LoadBossArena(20);
            var motion = Read(Enemies[0], "Motion");
            int contacts = 0;
            object Attack() => Call(motion, "Play", "melee", Cell(Hero), (Action)(() => contacts++));
            float speed = Time.timeScale;
            Time.timeScale = 0;
            yield return null;
            var first = Attack();
            yield return null;
            Assert.AreEqual(0f, Read(motion, "_elapsed"));
            Call(motion, "Cancel");
            Time.timeScale = speed;
            yield return AwaitBoss(first);
            Assert.AreEqual(0, contacts);
            yield return AwaitBoss(Attack());
            Assert.AreEqual(1, contacts);
            yield return AwaitBoss(Attack());
            Assert.AreEqual(2, contacts);
        }

        [UnityTest]
        public IEnumerator BossMotionTwinsWarmProfile()
        {
            yield return LoadBossArena(100);
            yield return HurtBoss(Enemies[0], 300);
            yield return BossResponse();
            PlaceForField(RouteCell(1, 4));
            yield return BossResponse();
            yield return BossResponse();
            Assert.AreEqual("Rays", NextAttack);
            Assert.IsNotEmpty((int[])Read(NextBoss, "Echo"));
            CheckVisibleAttacks();
            var axe = Read(Enemies[0], "Motion");
            var crown = Read(Enemies[1], "Motion");
            var draw = axe.GetType().GetMethod("Render", Members);
            var a = (Action)draw.CreateDelegate(typeof(Action), axe);
            var b = (Action)draw.CreateDelegate(typeof(Action), crown);
            float speed = Time.timeScale;
            Time.timeScale = .2f;
            yield return null;
            var response = Call(Enemies[0], "Action");
            yield return Until(() => (float)Read(crown, "_elapsed") > .09f, "Visible fire rays");
            Assert.AreEqual("echo", Read(axe, "_action"));
            Assert.AreEqual("rays", Read(crown, "_action"));
            Time.timeScale = .02f;
            const int frames = 24;
            float total = 0, slowest = 0;
            long peak = 0;
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                float ms = 1000f * Time.unscaledDeltaTime;
                total += ms;
                slowest = Mathf.Max(slowest, ms);
                peak = Math.Max(peak, Profiler.GetTotalAllocatedMemoryLong());
            }
            Assert.AreEqual("rays", Read(crown, "_action"));
            // Same pose, no reflection, no editor coroutine or test runner within the GC sample.
            const int repetitions = 128;
            for (int i = 0; i < 8; i++) { a(); b(); }
            var timer = System.Diagnostics.Stopwatch.StartNew();
            long baseline = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < repetitions; i++) { a(); b(); }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - baseline;
            timer.Stop();
            Debug.Log($"FX-03 Unity PlayMode, twins + rays, {frames} frames: mean {total/frames:F3} ms, " +
                $"max {slowest:F3} ms, Unity allocated peak {peak} B. Two Render calls after warm-up: " +
                $"{timer.Elapsed.TotalMilliseconds/repetitions:F4} ms, {bytes} B / {repetitions} pairs.");
            Time.timeScale = 0;
            yield return Snapshot("motion-twins-rays");
            Time.timeScale = speed;
            yield return AwaitBoss(response);
            Assert.AreEqual("Rotate", NextAttack);
            CheckVisibleAttacks();
        }
    }
}
#endif

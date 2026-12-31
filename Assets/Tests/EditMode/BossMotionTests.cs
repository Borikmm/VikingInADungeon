using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class BossMotionTests
    {
        private static readonly Type Atlas = Type.GetType("BossAtlas, Assembly-CSharp", true);
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private object _atlas;

        [OneTimeSetUp]
        public void Load() => _atlas = Atlas.GetProperty("Current", BindingFlags.Static | BindingFlags.NonPublic)
            .GetValue(null);

        private static T Value<T>(object source, string name) =>
            (T)source.GetType().GetField(name, Internal).GetValue(source);

        private IEnumerable<object> Layers(int scene, float time)
        {
            var frame = (IEnumerable)Atlas.GetMethod("Frame", Internal).Invoke(_atlas, new object[] { scene, time });
            return frame.Cast<object>();
        }

        private static string ArtName(object layer) => Value<string>(Value<object>(layer, "Art"), "Name");

        private string[] Pose(int scene, float time) => Layers(scene, time).Select(ArtName).ToArray();

        [Test]
        public void AtlasHasNoTrimOrSamplingOutsideTheImportedSheets()
        {
            var sheets = new Dictionary<string, Texture2D>();
            foreach (var art in Value<Array>(_atlas, "Parts"))
            {
                string key = Value<string>(art, "Sheet");
                if (!sheets.TryGetValue(key, out var texture))
                {
                    texture = Resources.Load<Texture2D>("Saga/Motion/" + key);
                    Assert.IsTrue(texture, key);
                    Assert.AreEqual(2048, texture.width, key);
                    Assert.AreEqual(2048, texture.height, key);
                    Assert.AreEqual(1, texture.mipmapCount, key);
                    Assert.AreEqual(TextureWrapMode.Clamp, texture.wrapMode, key);
                    Assert.AreEqual(FilterMode.Bilinear, texture.filterMode, key);
                    sheets.Add(key, texture);
                }
                foreach (var rect in Value<Rect[]>(art, "Frames"))
                {
                    Assert.That(rect.xMin >= 2 && rect.yMin >= 2 && rect.xMax <= texture.width - 2
                        && rect.yMax <= texture.height - 2 && rect.width >= 2 && rect.height >= 2,
                        Value<string>(art, "Name"));
                }
            }
            CollectionAssert.AreEquivalent(new[] { "Hall", "Actors", "Impacts", "Inferno" }, sheets.Keys);
            Assert.AreEqual(32, Value<float[][]>(_atlas, "Links").Length);
        }

        [Test]
        public void ThrowKeepsOneGripButLeavesNoSecondAxeUntilCatch()
        {
            Assert.Contains("Warden/Axe", Pose(6, .63f));
            var inFlight = Pose(6, 1.04f);
            Assert.Contains("Warden/Grip", inFlight);
            CollectionAssert.DoesNotContain(inFlight, "Warden/Axe");
            Assert.Contains("Warden/Axe", Pose(6, 1.60f));
            Assert.Contains("Jarl/Axe", Pose(8, 1.13f));
            Assert.Contains("Jarl/Plate4", Pose(12, 1.54f));
        }

        [Test]
        public void FirePhasesRetainHornsAndIndependentPartsAtTheCorrectMoments()
        {
            Assert.Contains("Lord/LeftHorn", Pose(101, .5f));
            foreach (var (id, side) in new[] { (102, "Left"), (107, "Right") })
            {
                string horn = "Lord/" + side + "Horn";
                object Horn(float at) => Layers(id, at).Single(layer => ArtName(layer) == horn);
                Assert.AreEqual(1, Value<int>(Horn(.8f), "Role"), "Attached to helmet");
                Assert.Contains("Lord/" + side + "Stump", Pose(id, .9f));
                Assert.AreEqual(7, Value<int>(Horn(.9f), "Role"), "Single detached fragment");
                var falling = Horn(1.94f);
                Assert.AreEqual(7, Value<int>(falling, "Role"));
                Assert.Less(Value<float>(falling, "Alpha"), .04f);
                CollectionAssert.DoesNotContain(Pose(id, 2f), horn);
            }
            Assert.Contains("Lord/RightHorn", Pose(102, 1.94f));
            Assert.Contains("Lord/LeftStump", Pose(107, 1.94f));
            Assert.Contains("Crown/Diadem", Pose(109, 2));
            Assert.Contains("Lord/Axe", Pose(110, 0));
            Assert.Contains("Crown/Ruby", Pose(110, 0));
            Assert.IsEmpty(Pose(113, 1.95f));
        }

        [Test]
        public void BlendedSamplesKeepDiscreteKeysAndDoNotDuplicateFlyingWeapon()
        {
            object Sample(float time) => Atlas.GetMethod("SamplePose", Internal)
                .Invoke(_atlas, new object[] { 6, time });
            string[] Names(object pose)
            {
                var type = pose.GetType();
                var part = type.GetProperty("Item", Internal);
                int count = (int)type.GetProperty("Count", Internal).GetValue(pose);
                return Enumerable.Range(0, count).Select(i => Value<string>(Value<object>(
                    part.GetValue(pose, new object[] { i }), "Art"), "Name")).ToArray();
            }
            int blends = 0;
            for (int i = 0; i < 57; i++)
            {
                var left = Pose(6, (i + .01f) / 30f);
                CollectionAssert.AreEqual(left, Names(Sample(i / 30f)));
                var mid = Sample((i + .5f) / 30f);
                CollectionAssert.AreEqual(left, Names(mid), "Grip swap must follow the discrete key");
                if (Value<float>(mid, "_fraction") > 0) blends++;
            }
            Assert.Greater(blends, 40);
        }

        [TestCase("throw", 1.76f, .86f, .47f, .96f)]
        [TestCase("strip", .98f, .29f, .15f, .635f)]
        [TestCase("jump", 1.06f, .64f, .345f, .5725f)]
        [TestCase("jump", 1.35f, .64f, .345f, .735f)]
        [TestCase("chase", 1.36f, .64f, .345f, .735f)]
        [TestCase("echo", .68f, 0, 0, .385f)]
        [TestCase("rays", .72f, 0, 0, .385f)]
        public void ClockMatchesRealContactAndFinalSample(string move, float finish, float hit, float at, float end)
        {
            var type = Type.GetType("BossClock, Assembly-CSharp", true);
            var pace = type.GetMethod("For", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { move, false, move != "throw", finish });
            var convert = type.GetMethod("Source", Internal);
            float Sample(float t) => (float)convert.Invoke(pace, new object[] { t, finish });
            Assert.AreEqual(hit, Sample(at), .00001f);
            Assert.Less(Sample(end - .001f), finish);
            Assert.AreEqual(finish, Sample(end), .00001f);
            if (move == "throw")
            {
                var flight = Type.GetType("BossMotion, Assembly-CSharp", true)
                    .GetMethod("AxeInFlight", BindingFlags.Static | BindingFlags.NonPublic);
                bool Flying(float t) => (bool)flight.Invoke(null, new object[] { .18f + Sample(t) });
                Assert.IsFalse(Flying(.249f));
                Assert.IsTrue(Flying(.25f));
                Assert.IsTrue(Flying(.749f));
                Assert.IsFalse(Flying(.75f));
            }
            foreach (float dt in new[] { 1f / 30, 1f / 60, 4f })
            {
                float last = -1;
                int contacts = 0;
                for (float time = 0; time <= end + dt; time += dt)
                {
                    float current = Sample(time);
                    Assert.GreaterOrEqual(current, last);
                    if (last < hit && current >= hit) contacts++;
                    last = current;
                }
                Assert.AreEqual(1, contacts);
            }
        }

        [Test]
        public void AttackFramesDoNotRepeatAfterTheLastSample()
        {
            var art = Atlas.GetProperty("Item", Internal).GetValue(_atlas, new object[] { "Fire/AxeArc" });
            int Sample(float time) => (int)art.GetType().GetMethod("Sample", Internal).Invoke(art, new object[] { time });
            Assert.AreEqual(-1, Sample(-.01f));
            Assert.GreaterOrEqual(Sample(.12f), 0);
            Assert.AreEqual(-1, Sample(.46f));
        }
    }
}

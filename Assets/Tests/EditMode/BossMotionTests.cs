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

        private string[] Pose(int scene, float time)
        {
            var frame = (IEnumerable)Atlas.GetMethod("Frame", Internal).Invoke(_atlas, new object[] { scene, time });
            return frame.Cast<object>().Select(layer => Value<string>(Value<object>(layer, "Art"), "Name")).ToArray();
        }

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
            var second = Pose(102, 1.94f);
            Assert.Contains("Lord/LeftStump", second);
            Assert.Contains("Lord/RightHorn", second);
            var third = Pose(107, 1.94f);
            Assert.Contains("Lord/RightStump", third);
            CollectionAssert.DoesNotContain(third, "Lord/RightHorn");
            Assert.Contains("Crown/Diadem", Pose(109, 2));
            Assert.Contains("Lord/Axe", Pose(110, 0));
            Assert.Contains("Crown/Ruby", Pose(110, 0));
            Assert.IsEmpty(Pose(113, 1.95f));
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

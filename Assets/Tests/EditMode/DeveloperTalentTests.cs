#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Viking.Tests
{
    public sealed class DeveloperTalentTests
    {
        [Serializable]
        private sealed class Catalog
        {
            public Entry[] paths = null;
            public Entry[] talents = null;
        }

        [Serializable]
        private sealed class Entry
        {
            public string id = null;
            public string name = null;
            public string path = null;
            public string[] excluded = null;
            public int icon = 0;
            public Rank[] ranks = null;
        }

        [Serializable]
        private sealed class Rank
        {
            public string id = null;
            public string description = null;
            public string technical = null;
            public int weight = 0;
        }

        [Test]
        public void DeveloperTreeExportsEveryTalentAndEveryResolvedRank()
        {
            var exporter = Type.GetType("DeveloperExport, Assembly-CSharp", true);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var json = (string)exporter.GetMethod("Export", flags).Invoke(null, null);
            var catalog = JsonUtility.FromJson<Catalog>(json);
            var talents = catalog.talents;
            Assert.AreEqual(5, catalog.paths.Length);
            Assert.AreEqual(52, talents.Length);
            Assert.AreEqual(52, talents.Select(t => t.id).Distinct().Count());
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 41).Concat(Enumerable.Range(44, 11)), talents.Select(t => t.icon));
            Assert.AreEqual(24, talents.Count(t => t.path == "None"));
            Assert.AreEqual(3, talents.Single(t => t.id == "CheatDeath").ranks.Length);
            Assert.AreEqual(1, talents.Single(t => t.id == "Thor").ranks.Length);
            Assert.AreEqual("Thrower", talents.Single(t => t.id == "Bounce").path);
            CollectionAssert.AreEqual(new[] { "Thrower" }, talents.Single(t => t.id == "Split").excluded);
            foreach (var path in catalog.paths) Assert.IsTrue(talents.Any(t => t.path == path.id), path.id);
            foreach (var talent in talents)
            {
                Assert.IsNotEmpty(talent.name);
                Assert.IsNotEmpty(talent.ranks, talent.id);
                foreach (var rank in talent.ranks)
                {
                    Assert.IsNotEmpty(rank.id, talent.id);
                    Assert.IsNotEmpty(rank.description, rank.id);
                    Assert.IsNotEmpty(rank.technical, rank.id);
                    StringAssert.DoesNotContain("{", rank.description + rank.technical, rank.id);
                    if (talent.id == "Thor") Assert.AreEqual(0, rank.weight);
                    else Assert.Greater(rank.weight, 0, rank.id);
                }
            }
            if (Environment.GetEnvironmentVariable("VIKING_TALENT_EXPORT") == "1")
            {
                var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/yg24"));
                exporter.GetMethod("Write", flags).Invoke(null, new object[] { folder, json });
            }
        }
    }
}
#endif

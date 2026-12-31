#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Viking.Tests
{
    public sealed class WebProfileTests
    {
        private static readonly MethodInfo Restore = Type.GetType("GameInfoManager, Assembly-CSharp", true)
            .GetMethod("RestoreWebProfile", BindingFlags.Static | BindingFlags.NonPublic);
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Application.temporaryCachePath, "VikingProfile-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "gameInfo.json"), "{\"name\":\"Гость\"}");
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_root, true);
        }

        private string Open(string slot, Func<string, string> restore) =>
            (string)Restore.Invoke(null, new object[] { _root, slot, restore });

        [Test]
        public void AccountRestoreReplacesAllFourFilesWithoutChangingTheGuest()
        {
            string account = Path.Combine(_root, "player-1");
            Directory.CreateDirectory(account);
            File.WriteAllText(Path.Combine(account, "rewards.json"), "{\"old\":true}");
            string input = null;
            string directory = Open("player-1", profiles =>
            {
                input = profiles;
                return "{\"gameInfo\":\"{\\\"name\\\":\\\"Воин\\\"}\",\"achievements\":\"{\\\"quest\\\":1}\"," +
                    "\"achievementsOpen\":\"{\\\"quest\\\":true}\",\"rewards\":null}";
            });
            Assert.AreEqual(account, directory);
            StringAssert.Contains("\"local\":{\"gameInfo\":null", input);
            StringAssert.Contains("\"guest\":{\"gameInfo\":\"{\\\"name\\\":\\\"Гость\\\"}\"", input);
            StringAssert.Contains("\"rewards\":\"{\\\"old\\\":true}\"", input);
            Assert.AreEqual("{\"name\":\"Воин\"}", File.ReadAllText(Path.Combine(directory, "gameInfo.json")));
            Assert.AreEqual("{\"quest\":1}", File.ReadAllText(Path.Combine(directory, "achievements.json")));
            Assert.AreEqual("{\"quest\":true}", File.ReadAllText(Path.Combine(directory, "achievementsOpen.json")));
            Assert.False(File.Exists(Path.Combine(directory, "rewards.json")));
            Assert.AreEqual("{\"name\":\"Гость\"}", File.ReadAllText(Path.Combine(_root, "gameInfo.json")));
        }

        [Test]
        public void NoReplacementKeepsTheOriginalGuestAndAccountSeparate()
        {
            Assert.AreEqual(_root, Open("", _ => ""));
            string directory = Open("player-2", _ => "");
            Assert.AreEqual(Path.Combine(_root, "player-2"), directory);
            Assert.False(File.Exists(Path.Combine(directory, "gameInfo.json")));
            Assert.AreEqual("{\"name\":\"Гость\"}", File.ReadAllText(Path.Combine(_root, "gameInfo.json")));
        }

        [Test]
        public void PartialResponseDoesNotDeleteLocalFiles()
        {
            var error = Assert.Throws<TargetInvocationException>(() => Open("", _ => "{\"gameInfo\":null}"));
            Assert.IsInstanceOf<InvalidDataException>(error.InnerException);
            Assert.AreEqual("{\"name\":\"Гость\"}", File.ReadAllText(Path.Combine(_root, "gameInfo.json")));
        }
    }
}
#endif

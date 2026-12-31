#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private sealed class AudibleSession : IDisposable
        {
            private readonly bool _hadVolume = PlayerPrefs.HasKey("SoundVolume");
            private readonly float _volume = PlayerPrefs.GetFloat("SoundVolume");

            public AudibleSession() => PlayerPrefs.SetFloat("SoundVolume", 1f);

            public void Dispose()
            {
                if (_hadVolume) PlayerPrefs.SetFloat("SoundVolume", _volume);
                else PlayerPrefs.DeleteKey("SoundVolume");
            }
        }

        private static AudioSource PlayingTheme(string name)
        {
            var source = Find("MusicManager").GetComponents<AudioSource>().Single(s => s.loop && s.isPlaying);
            Assert.AreEqual(name, source.clip.name);
            return source;
        }

        private static int LastSoundFrame(string name)
        {
            var frames = (IDictionary)Read(Find("MusicManager"), "_lastFrames");
            return frames.Contains(name) ? (int)frames[name] : -1;
        }

        [UnityTest]
        public IEnumerator MusicFollowsHubDefenseAndRewardChoice()
        {
            using var audio = new AudibleSession();
            yield return LoadAtHall(21);
            var main = PlayingTheme("Runelight");
            OpenMarketAfterDeath();
            yield return null;
            PlayingTheme("Hearth");
            Click("HubBack");
            Assert.AreSame(main, PlayingTheme("Runelight"));
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(-1, LastSoundFrame("Depart"), "Continuing an expedition is silent");
            var build = Read(Hero, "Build");
            Assert.IsNull(GameObject.Find("WardShatter"));
            float speed = Time.timeScale;
            Time.timeScale = .35f;
            yield return null;
            Damage(Hero, (int)Read(build, "BlockPower") + 2);
            Assert.AreEqual(Time.frameCount, LastSoundFrame("ShieldBlock"));
            Assert.AreEqual(Time.frameCount, LastSoundFrame("WardBreak"));
            Assert.AreEqual(-1, LastSoundFrame("Hurt"));
            var shards = GameObject.Find("WardShatter").GetComponent<UnityEngine.UI.Image>();
            Assert.IsTrue(shards.enabled);
            Assert.IsFalse(shards.raycastTarget);
            yield return new WaitForSeconds(.11f);
            Time.timeScale = 0;
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(2 * 8 * 3, shards.canvasRenderer.GetMesh().vertexCount);
            yield return Snapshot("ward-shatter");
            Time.timeScale = speed;
            yield return Until(() => !shards.enabled, "Ward effect ends");
            yield return OpenRewardChoice();
            var forge = PlayingTheme("Forge");
            Click("InspectBoard");
            Assert.AreSame(forge, PlayingTheme("Forge"));
            Click("BackToRewards");
            yield return null;
            Assert.AreSame(forge, PlayingTheme("Forge"));
            EventSystem.current.SetSelectedGameObject(null);
            var card = RewardButtons().First(b => !(bool)Read(b.GetComponent(GameType("RewardCard")), "_focused"));
            card.Select();
            Assert.AreEqual(Time.frameCount, LastSoundFrame("RewardFocus"));
            var click = LastSoundFrame("Button");
            int nextFloor = (int)JourneyValue("CurrentFloor") + 1;
            card.onClick.Invoke();
            yield return Until(() => LastSoundFrame("RewardChosen") >= 0, "reward confirmation");
            Assert.AreEqual(click, LastSoundFrame("Button"), "The reward replaces the regular click");
            // The new floor records encounters in this test's profile after the fade.
            yield return Until(() => (int)JourneyValue("CurrentFloor") == nextFloor, "descend after the reward");
            yield return Ready();
            Assert.AreSame(main, PlayingTheme("Runelight"));
        }
    }
}
#endif

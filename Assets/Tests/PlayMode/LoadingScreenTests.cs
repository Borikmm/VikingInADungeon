#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator LoadingShieldsTheHubAndCompletesBeforePlay()
        {
            yield return OpenDeveloperPanel();
            var start = (RectTransform)GameObject.Find("DevStart").transform;
            var camera = start.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            var startPoint = RectTransformUtility.WorldToScreenPoint(camera, start.TransformPoint(start.rect.center));
            PressVisibleButton("DevHub");
            var screen = GameObject.Find("LoadingScreen");
            Assert.IsTrue(screen);
            var ring = screen.transform.Find("RuneRing");
            var angle = ring.localRotation;
            var fill = screen.transform.Find("Progress").GetComponent<Image>();
            Assert.AreEqual(0, fill.fillAmount);
            // A second transition requested by a callback in this same frame must not win.
            GameType("BootStrap").GetMethod("LoadScene").Invoke(null, new object[] { 1 });
            // uGUI excludes graphics with depth -1 until their canvas has rendered.
            yield return null;
            var hits = new List<RaycastResult>();
            var pointer = new PointerEventData(EventSystem.current) { position = startPoint };
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreEqual("LoadingBackdrop", hits[0].gameObject.name);
            Assert.IsNull(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler));
            float deadline = Time.realtimeSinceStartup + 15;
            float previous = 0;
            bool saveImage = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("VIKING_TEST_IMAGES"));
            GameObject frame = null;
            while (screen && screen.activeSelf)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline);
                Assert.GreaterOrEqual(fill.fillAmount, previous);
                previous = fill.fillAmount;
                if (saveImage && !frame && previous > 0 && previous < 1)
                {
                    // BatchMode has no backbuffer. Freeze the actual UI for the destination camera.
                    frame = Object.Instantiate(screen);
                    frame.SetActive(false);
                    ((Behaviour)frame.GetComponent("LoadingScreen")).enabled = false;
                    Object.DontDestroyOnLoad(frame);
                }
                if (previous == 1f)
                {
                    Assert.AreNotEqual(angle, ring.localRotation);
                    Assert.AreEqual("100%", TreeText("LoadingScreen/Percentage"));
                }
                yield return null;
            }
            Assert.AreEqual(1f, previous);
            yield return Loaded("Menu");
            Assert.IsTrue(GameObject.Find("Hub"));
            Assert.IsFalse(GameObject.Find("LoadingScreen"));
            if (frame)
            {
                var canvas = frame.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = Camera.main;
                canvas.planeDistance = 1;
                frame.SetActive(true);
                yield return Snapshot("loading-hub");
                Object.Destroy(frame);
            }
        }
    }
}
#endif

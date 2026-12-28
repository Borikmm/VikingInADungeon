#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class QuizzImportTests
    {
        [Test]
        public void InactiveTooltipConstructionDoesNotLoadTheWorkbook()
        {
            var cache = Type.GetType("DataBook, Assembly-CSharp", true)
                .GetField("_data", BindingFlags.Static | BindingFlags.NonPublic);
            var prior = cache.GetValue(null);
            var host = new GameObject("Inactive tooltip");
            host.SetActive(false);
            try
            {
                cache.SetValue(null, null);
                host.AddComponent(Type.GetType("QuizzObject, Assembly-CSharp", true));
                Assert.IsNull(cache.GetValue(null), "Reading resources during construction breaks a clean import.");
            }
            finally
            {
                cache.SetValue(null, prior);
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
#endif

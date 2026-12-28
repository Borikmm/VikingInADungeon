using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class SpriteImportTests
    {
        [Test]
        public void EnlargedArtworkUsesNearestPixels()
        {
            var files = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Saga", "Assets/Resources/Sprites" });
            Assert.IsNotEmpty(files);
            foreach (var guid in files)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
                    Assert.AreEqual(FilterMode.Point, AssetDatabase.LoadAssetAtPath<Texture2D>(path).filterMode, path);
                }
            }
        }
    }
}

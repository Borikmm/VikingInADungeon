using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class SpriteImportTests
    {
        [TestCase("Saga/BattleHud.png", FilterMode.Bilinear)]
        [TestCase("Saga/Talents.png", FilterMode.Bilinear)]
        [TestCase("Saga/Menu.png", FilterMode.Bilinear)]
        [TestCase("Sprites/UI/CloseSprite.png", FilterMode.Bilinear)]
        [TestCase("Sprites/UI/Menu/BG.jpg", FilterMode.Bilinear)]
        [TestCase("Sprites/Weapons/Axe.png", FilterMode.Point)]
        [TestCase("Sprites/Player/Player.png", FilterMode.Point)]
        [TestCase("Sprites/Enemys/Knight.png", FilterMode.Point)]
        public void ArtworkRetainsItsIndividualFilter(string asset, FilterMode expected)
        {
            string path = "Assets/Resources/" + asset;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.IsNotNull(importer, path);
            Assert.IsNotNull(texture, path);
            Assert.AreEqual(expected, importer.filterMode, path);
            Assert.AreEqual(expected, texture.filterMode, path);
        }
    }
}

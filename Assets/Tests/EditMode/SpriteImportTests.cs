using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class SpriteImportTests
    {
        [TestCase("LegendTemple", 792, 528)]
        [TestCase("Banners", 2048, 2048)]
        [TestCase("Landscape", 800, 800)]
        public void LargePanelsKeepEnoughDetailForFullHd(string sheet, int width, int height)
        {
            var texture = Resources.Load<Texture2D>("Saga/" + sheet);
            Assert.IsNotNull(texture, sheet);
            Assert.GreaterOrEqual(texture.width, width);
            Assert.GreaterOrEqual(texture.height, height);
            Assert.Greater(texture.mipmapCount, 1, "The same artwork is also used at smaller sizes.");
        }

        [TestCase("TraineesPortraits", 2048)]
        [TestCase("AsgardPortraits", 2048)]
        [TestCase("HirdPortraits", 1024)]
        [TestCase("JarlsPortraits", 1024)]
        [TestCase("FrostPortraits", 1024)]
        [TestCase("DragonPortraits", 1024)]
        public void PortraitSheetsKeepCompressedMipChains(string sheet, int width)
        {
            var texture = Resources.Load<Texture2D>("Saga/" + sheet);
            Assert.AreEqual(width, texture.width, sheet);
            Assert.AreEqual(1024, texture.height, sheet);
            Assert.Greater(texture.mipmapCount, 1, sheet);
            Assert.IsFalse(texture.isReadable, sheet);
            Assert.IsTrue(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(texture.graphicsFormat),
                $"{sheet} imported as {texture.graphicsFormat}");
        }

        [TestCase("SagaSprite")]
        [TestCase("SagaUI")]
        public void DetailShaderImportsWithoutErrors(string name)
        {
            var shader = Resources.Load<Shader>("Shaders/" + name);
            Assert.IsNotNull(shader, name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name);
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_DetailBias"), 0);
        }

        [TestCase("Trainees")]
        [TestCase("Hird")]
        [TestCase("Jarls")]
        [TestCase("Frost")]
        [TestCase("Dragon")]
        [TestCase("Asgard")]
        [TestCase("Raiders")]
        [TestCase("Bulwarks")]
        [TestCase("Companions")]
        [TestCase("Cast")]
        [TestCase("Paths")]
        public void FieldFiguresBlendAdjacentDetailLevels(string sheet)
        {
            var texture = Resources.Load<Texture2D>("Saga/" + sheet);
            Assert.IsNotNull(texture, sheet);
            Assert.AreEqual(FilterMode.Trilinear, texture.filterMode, sheet);
            Assert.Greater(texture.mipmapCount, 1, sheet);
            Assert.IsFalse(texture.isReadable, sheet);
        }

        [Test]
        public void BothBossArenasHaveAnimatedBackgrounds()
        {
            var shader = Resources.Load<Shader>("Shaders/Arena");
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_Phase"), 0);
            foreach (string sheet in new[] { "GateHall", "IceShip", "BossDecor" })
                Assert.IsNotNull(Resources.Load<Texture2D>("Saga/" + sheet), sheet);
        }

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

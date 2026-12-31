using System.IO;
using UnityEditor;
using UnityEngine;

// Keep the website's 3 x 2 PNGs intact. WebGL needs power-of-two dimensions
// for these compressed mip chains. Extend the canvas without stretching faces.
internal sealed class PortraitImporter : AssetPostprocessor
{
    private void OnPostprocessTexture(Texture2D texture)
    {
        if (assetPath is not ("Assets/Resources/Saga/TraineesPortraits.png"
            or "Assets/Resources/Saga/HirdPortraits.png"
            or "Assets/Resources/Saga/JarlsPortraits.png"
            or "Assets/Resources/Saga/FrostPortraits.png"
            or "Assets/Resources/Saga/DragonPortraits.png"
            or "Assets/Resources/Saga/AsgardPortraits.png"))
        {
            return;
        }

        // The importer has already selected the compressed format and rounded both
        // axes up. Replace its stretched preview with the original pixels.
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!source.LoadImage(File.ReadAllBytes(assetPath)) ||
                source.width > texture.width || source.height > texture.height)
            {
                LogError("The portrait atlas must fit inside the imported texture.");
                return;
            }
            texture.SetPixels32(new Color32[texture.width * texture.height]);
            texture.SetPixels32(0, 0, source.width, source.height, source.GetPixels32());
            texture.Apply();
        }
        finally
        {
            Object.DestroyImmediate(source);
        }
    }
}

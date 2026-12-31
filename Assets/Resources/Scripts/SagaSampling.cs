using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Two render paths share the same detail targets. Never modify a shared texture:
// Objects contains both the stone floor and independently scaled items.
internal static class SagaSampling
{
    // On the board a whole figure can be as small as 66 px. Keep finer mips
    // than for the same art in a large menu illustration.
    private const float FieldActor = -1.15f;
    private const float Portrait = -.65f;
    private const float Item = -.58f;
    private const float Interface = -.50f;
    private const float Tile = -.34f;
    private static readonly Dictionary<(bool ui, float bias), Material> Materials = new();
    private static Material _ice;

    internal static void Frost(SpriteRenderer tile)
    {
        if (!_ice)
        {
            _ice = new Material(tile.sharedMaterial) { name = "Frozen deck" };
            _ice.EnableKeyword("FROZEN_DECK");
        }
        tile.sharedMaterial = _ice;
    }

    // Reused slots can switch between different atlases and plain UI sprites.
    internal static void SetIcon(Image image, Sprite sprite)
    {
        if (image.sprite == sprite) return;
        image.sprite = sprite;
        Apply(image);
    }

    internal static void Apply(Image image)
    {
        image.material = For(image.sprite, true);
    }

    internal static void Apply(SpriteRenderer renderer)
    {
        var material = For(renderer.sprite, false);
        if (material)
        {
            renderer.sharedMaterial = material;
        }
    }

    private static Material For(Sprite sprite, bool ui)
    {
        if (!sprite || !sprite.texture || sprite.texture.mipmapCount <= 1)
        {
            return null;
        }

        var texture = sprite.texture;
        float target = texture.name switch
        {
            "Objects" => sprite.name is "Objects0" or "Objects1" ? Tile : Item,
            "Cast" or "Paths" or "Raiders" or "Bulwarks" or "Companions"
                or "Trainees" or "Hird" or "Jarls" or "Frost" or "Dragon" or "Asgard"
                => ui ? Portrait : FieldActor,
            "Lords" or "Portraits" or "TraineesPortraits" or "HirdPortraits" or "JarlsPortraits"
                or "FrostPortraits" or "DragonPortraits" or "AsgardPortraits" or "VictoryViking" => Portrait,
            "Arsenal" or "ForgeAxe" or "ForgeAxes" or "Bows" or "MasterBows" or "Fist"
                or "FieldRelics" or "HallRelics" or "HubGoods" or "Symbols" or "Talents"
                or "CommonTalent" or "Legacy" or "Landscape" => Item,
            "DungeonDecor" => Tile,
            "Frames" or "Plates" or "Banners" or "ForgePanel" or "Insignia" or "Tasks"
                or "Cards" or "Actions" or "ActionsArcher" or "RewardPlates" or "Trim"
                or "Shops" or "Temple" or "TempleMarks" or "TempleStages" or "LegendTemple"
                or "Construction" or "DefeatSkull" or "Loading" or "Tavern" => Interface,
            _ => 0
        };
        if (target == 0)
        {
            return null;
        }

        // WebGL has no per-sampler LOD bias. Native samplers already apply the
        // importer's offset, so only add the difference on those backends.
        bool shaderOnly = Application.platform == RuntimePlatform.WebGLPlayer ||
            SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES3;
        float bias = shaderOnly ? target : target - texture.mipMapBias;
        if (!Materials.TryGetValue((ui, bias), out var material) || !material)
        {
            var shader = Resources.Load<Shader>(ui ? "Shaders/SagaUI" : "Shaders/SagaSprite");
            if (!shader || !shader.isSupported)
            {
                return null;
            }
            material = new Material(shader) { name = ui ? "Saga UI" : "Saga sprite" };
            material.SetFloat("_DetailBias", bias);
            Materials[(ui, bias)] = material;
        }
        return material;
    }
}

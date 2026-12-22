using TMPro;
using UnityEngine;

// A read-only view of the next hit, before the target's own defenses.
internal sealed class DamageMedallion
{
    private static Sprite _face;
    private readonly TMP_Text _amount;
    private readonly TMP_Text _action;

    public DamageMedallion(Transform parent)
    {
        if (!_face)
        {
            _face = DrawFace();
        }
        var disc = SagaHud.Image(parent, "DamageMedallion", _face).transform;
        SagaHud.Place(disc, 0, 1, 210, 210, 158, -345);

        var header = Caption(disc, "Урон", 38, 0, 53, 116);
        header.color = SagaMenu.Gold;
        _amount = Caption(disc, "", 81, 26, 1, 92);
        _amount.name = "DamageValue";
        _amount.fontStyle = FontStyles.Bold;
        _amount.enableAutoSizing = true;
        _amount.fontSizeMin = 52;
        _amount.fontSizeMax = 81;
        _action = Caption(disc, "", 33, 0, -51, 135);
        _action.name = "DamageAction";
        _action.enableAutoSizing = true;
        _action.fontSizeMin = 26;
        _action.fontSizeMax = 33;
    }

    private static TMP_Text Caption(Transform parent, string title, float size, float x, float y, float width)
    {
        var label = SagaHud.Text(parent, title, size);
        label.alignment = TextAlignmentOptions.Midline;
        SagaHud.Place(label.transform, .5f, .5f, width, size * 1.5f, x, y);
        return label;
    }

    public void Refresh(Player player, bool knifeUnlocked)
    {
        var build = player.Build;
        string action;
        int damage;
        bool useKnife = knifeUnlocked && (player.ModeNow is PlayerAttackMode || !build.CanShoot);
        if (player is PlayerArcher && !useKnife)
        {
            action = "Выстрел";
            damage = build.ShotDamage;
        }
        else if (player.HasAxe && player.ModeNow is PlayerVikingRangeAttackMode)
        {
            action = "Бросок";
            damage = build.PreviewAttack(player.ThrowPower, true);
        }
        else
        {
            action = player is PlayerArcher ? "Нож" : player.HasAxe ? "Удар" : "Кулак";
            damage = build.PreviewAttack(player.MeleePower, player.HasAxe);
        }

        _action.text = action;
        _amount.text = damage > 0 ? damage.ToString() : "—";
        _amount.color = damage == 0 ? Color.gray : SagaMenu.Cream;
    }

    private static Sprite DrawFace()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = i % size - size / 2;
            int y = i / size - size / 2;
            pixels[i] = Pixel(x, y);
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Saga damage medallion",
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
    }

    private static readonly Color32 Ink = new(18, 19, 20, 255);
    private static readonly Color32 Brass = new(213, 122, 35, 255);
    private static readonly Color32 Gold = new(255, 190, 64, 255);
    private static readonly Color32 Light = new(255, 238, 162, 255);

    private static Color32 Pixel(int x, int y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        if (r > 126)
        {
            return default;
        }
        // Inlaid garnets at the compass points and an engraved double brass rim.
        int a = Mathf.Abs(x);
        int b = Mathf.Abs(y);
        int stud = Mathf.Abs(Mathf.Max(a, b) - 114) + Mathf.Min(a, b);
        if (stud <= 12)
        {
            if (stud > 9)
            {
                return Ink;
            }
            if (stud > 6)
            {
                return Gold;
            }
            return y % 114 > 0 ? new Color32(255, 104, 43, 255) : new Color32(188, 40, 18, 255);
        }
        if (r > 122 || r is > 110 and < 114 || r is > 99 and < 104)
        {
            return Ink;
        }
        if (r > 119)
        {
            return y > x ? Light : Gold;
        }
        if (r > 114)
        {
            return y > x ? Gold : Brass;
        }
        if (r > 104)
        {
            return Gold;
        }
        if (r > 97)
        {
            return Brass;
        }

        // Echo the sword on the enemy stat plates. Coordinates run along and across the blade.
        int along = x + 43 + y;
        int across = x + 43 - y;
        int width = Mathf.Abs(across);
        if (along >= -52 && along <= 52)
        {
            if (along <= -42 && width <= 10)
            {
                return Gold;
            }
            if (along < -26 && width <= 6)
            {
                return along % 6 < -3 ? Brass : new Color32(171, 49, 18, 255);
            }
            if (along >= -26 && along <= -17 && width < 24)
            {
                return along > -21 ? Light : Gold;
            }
            if (along > -17 && width < 12 && along + width * 2 <= 52)
            {
                return across < 0 ? new Color32(242, 255, 250, 255) : new Color32(113, 178, 191, 255);
            }
        }

        // Stable speckle avoids advancing the random stream used for floor generation.
        int grain = (x * 53 ^ y * 251 ^ x * y * 13) & 15;
        int glow = 16 - (int)(r * .16f);
        return new Color32((byte)(3 + grain / 2), (byte)(29 + grain + glow), (byte)(29 + grain + glow), 255);
    }
}

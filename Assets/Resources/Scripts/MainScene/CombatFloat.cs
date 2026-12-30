using DG.Tweening;
using TMPro;
using UnityEngine;

internal static class CombatFloat
{
    internal static void BossHint(DungeonBoss boss, string message)
    {
        if (!boss.Active) return;
        // Keep all warning cells and the faces of both parts visible during the tip.
        var canvas = GameObject.Find("Canvas").transform;
        var old = canvas.Find("Boss hint");
        if (old)
        {
            old.gameObject.SetActive(false);
            Object.Destroy(old.gameObject);
        }
        var root = SagaMenu.Create(canvas, "Boss hint");
        root.SetAsFirstSibling();
        SagaHud.Place(root, 1, 1, 300, 146, -172, -210);
        ForgeHud.Plate(root, "frame/steel");
        var label = ForgeHud.Label(root, message, 150, 73, 253, 110, 30);
        label.color = ForgeHint.Gold;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMax = 30;
        root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        DOTween.Sequence().SetLink(root.gameObject).AppendInterval(2.2f)
            .Append(root.DOScale(Vector3.zero, .22f)).OnComplete(() => Object.Destroy(root.gameObject));
    }

    internal static void Damage(BaseEntity target, int loss)
    {
        if (loss <= 0 || !target || !target.ThisMapSell)
        {
            return;
        }
        if (target.DamageSources is { Count: > 0 } effects)
        {
            Card(target, effects, "−" + loss);
            return;
        }
        bool lord = target is DungeonBoss && Campaign.CurrentFloor == 100;
        float side = lord && target.ThisMapSell.X >= target.Map.GetPlayerCell().X ? 1f : -1f;
        var root = Root(target, "HitNumber", side * .34f);
        Backing(root, loss >= 10 ? .92f : .69f, .52f);
        var label = Label(root, "−" + loss, 5.2f, target is Player ? new Color32(255, 103, 90, 255) : Color.white);
        Rise(root, label, side * .16f);
    }

    // Show each pool actually spent. A blue heart absorbs damage, it doesn't reduce the hit to zero.
    internal static void Received(Player hero, int red, int blue, bool guard, bool block, bool rune)
    {
        if (!hero.ThisMapSell)
        {
            return;
        }
        var build = hero.Build;
        bool crowd = build.BeforeCrowd >= 0;
        bool cover = build.Prevented > 0;
        if (!guard && !block && !rune && !crowd && !cover && blue == 0 && red > 0)
        {
            Damage(hero, red);
            return;
        }

        var root = Root(hero, "ReceivedHit", 0);
        root.position += Vector3.up * hero.CardHeight();
        var icons = new System.Collections.Generic.List<(string name, Sprite art)>();
        if (guard)
        {
            icons.Add(("Guard", VikingRewardsManager.TalentInfo(HeroPath.Berserker, PathTalent.Support, build.SupportRank).Icon()));
        }
        if (crowd)
        {
            icons.Add(("Crowd", Feats.Icon(Feat.Crowd)));
        }
        if (block)
        {
            icons.Add(("Shield", GuardianShield.Icon));
        }
        if (rune)
        {
            icons.Add(("Rune", HubArt.Rune(2)));
        }
        if (cover)
        {
            icons.Add(("Cover", Feats.Icon(Feat.Cover)));
        }
        if (build.ProtectedTurns > 0)
        {
            icons.Add(("Immunity", HubArt.Icon(Expedition.Item("immunity"))));
        }

        string value = blue > 0 ? $"<color=#66DFFF>−{blue}</color>" : "";
        if (red > 0)
        {
            value += (blue > 0 ? " " : "") + $"<color=#FF8979>−{red}</color>";
        }
        if (value.Length == 0)
        {
            value = Campaign.CurrentFloor == 100 && block ? DataBook.Text("FireFight.Block", "Блок") : "0";
        }
        if (icons.Count > 0)
        {
            value += $" <size=78%><color=#FFE4AD>({build.Incoming})</color></size>";
        }
        var label = Label(root, value, 4.5f, Color.white);
        float textWidth = label.preferredWidth;
        float symbols = icons.Count * .43f;
        float width = symbols + textWidth;
        label.rectTransform.sizeDelta = new Vector2(textWidth + .1f, .55f);
        label.transform.localPosition = Vector3.right * (symbols / 2);
        Backing(root, Mathf.Max(1f, width + .42f), .62f);

        for (int i = 0; i < icons.Count; i++)
        {
            var icon = new GameObject(icons[i].name).AddComponent<SpriteRenderer>();
            icon.transform.SetParent(root, false);
            SagaArt.Fit(icon, icons[i].art, .41f, .41f, 118);
            icon.transform.localPosition = Vector3.right * ((i + .5f) * .43f - width / 2);
        }
        Rise(root, label, -.07f);
    }

    internal static void Card(BaseEntity target, System.Collections.Generic.IList<Feat> effects, string value)
    {
        if (!target || !target.ThisMapSell)
        {
            return;
        }
        var root = Root(target, "TalentHit", -.14f);
        float offset = target.CardHeight();
        root.position += Vector3.up * offset;
        bool number = !string.IsNullOrEmpty(value);
        float icons = effects.Count * .41f;
        float width = number ? Mathf.Max(.67f, .22f * value.Length) : 1.24f;
        Backing(root, icons + width + .21f, .58f);
        for (int i = 0; i < effects.Count; i++)
        {
            var icon = new GameObject(effects[i].ToString()).AddComponent<SpriteRenderer>();
            icon.transform.SetParent(root, false);
            SagaArt.Fit(icon, Feats.Icon(effects[i]), .4f, .4f, 118);
            icon.transform.localPosition = Vector3.right * (i * .41f + .2f - (icons + width) / 2f);
        }
        var text = Label(root, number ? value : Feats.Name(effects[0]), number ? 4.1f : 2.8f,
            number ? Color.white : new Color32(255, 227, 144, 255));
        text.rectTransform.sizeDelta = new Vector2(width, .51f);
        text.enableAutoSizing = true;
        text.fontSizeMin = 1.5f;
        text.fontSizeMax = text.fontSize;
        text.transform.localPosition = Vector3.right * (icons * .5f);
        Rise(root, text, -.09f);
    }

    internal static void Coin(BaseEntity target, int amount)
    {
        if (amount <= 0 || !target || !target.ThisMapSell)
        {
            return;
        }
        var root = Root(target, "GoldEarned", .56f);
        Backing(root, amount >= 100 ? 1.47f : amount >= 10 ? 1.15f : .98f, .46f);
        var coin = new GameObject("Coin").AddComponent<SpriteRenderer>();
        coin.transform.SetParent(root, false);
        SagaArt.Fit(coin, HubArt.Coin, .39f, .39f, 118);
        coin.transform.localPosition = Vector3.left * (amount >= 100 ? .46f : .29f);
        var label = Label(root, "+" + amount, 3.8f, new Color32(255, 221, 78, 255));
        label.transform.localPosition = Vector3.right * .24f;
        Rise(root, label, .18f);
    }

    private static Transform Root(BaseEntity target, string name, float x)
    {
        var root = new GameObject(name).transform;
        root.SetParent(target.ThisMapSell.transform, true);
        // Keep the damage and gold together, clear of both HUD columns, including the outward drift.
        int column = target.ThisMapSell.X;
        float inset = column == 0 ? .69f : target.Map && column == target.Map.X - 1 ? -.96f : 0;
        root.position = target.ThisMapSell.transform.position + new Vector3(x + inset, .35f);
        return root;
    }

    private static void Backing(Transform parent, float width, float height)
    {
        var plate = new GameObject("Contrast").AddComponent<SpriteRenderer>();
        plate.transform.SetParent(parent, false);
        SagaArt.Fit(plate, SagaArt.Plate(4), width, height, 117);
        plate.color = new Color(1f, 1f, 1f, .94f);
    }

    private static TextMeshPro Label(Transform root, string value, float size, Color ink)
    {
        var text = new GameObject("Number", typeof(RectTransform)).AddComponent<TextMeshPro>();
        text.transform.SetParent(root, false);
        text.rectTransform.sizeDelta = new Vector2(1.7f, .72f);
        text.font = SagaHud.Readable;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = size;
        text.color = ink;
        text.outlineColor = new Color32(52, 16, 5, 255);
        text.outlineWidth = .29f;
        text.sortingOrder = 119;
        text.text = value;
        return text;
    }

    private static void Rise(Transform root, TextMeshPro label, float drift)
    {
        Vector3 full = root.localScale;
        root.localScale = full * .34f;
        DOTween.Sequence().SetLink(root.gameObject, LinkBehaviour.KillOnDisable)
            .Append(root.DOScale(full, .14f).SetEase(Ease.OutBack))
            .Insert(0, root.DOMove(root.position + new Vector3(drift, .72f), .85f).SetEase(Ease.OutQuad))
            .Insert(.57f, label.DOFade(0, .28f))
            .Insert(.64f, root.DOScale(Vector3.zero, .23f))
            .OnKill(() =>
            {
                if (root)
                {
                    Object.Destroy(root.gameObject);
                }
            });
    }
}

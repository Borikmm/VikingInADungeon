using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ExpeditionBar : MonoBehaviour
{
    private Player _hero;
    private Transform _canvas;
    private TMP_Text _wallet;
    private Transform _coin;
    private Transform _goal;
    private RectTransform _progress;
    private Image _aim;
    private int _shownGold = -1;
    private readonly List<Image> _slots = new();
    private bool _throwing;
    internal bool Throwing => _throwing;

    internal static ExpeditionBar Create(Player hero, GameObject result)
    {
        Transform canvas = result.transform.parent;
        var plate = SagaHud.Image(canvas, "Supplies", SagaArt.Plate(4));
        SagaHud.Place(plate.transform, 0, 0, 297, 101, 165, 205);
        var bar = plate.gameObject.AddComponent<ExpeditionBar>();
        bar._canvas = canvas;
        bar._hero = hero;
        plate.transform.SetAsFirstSibling();
        var coin = SagaHud.Image(plate.transform, "Coin", HubArt.Coin);
        coin.preserveAspect = true;
        bar._coin = coin.transform;
        bar._wallet = Caption(plate.transform, "", 42, 166, 60, 36, 0);
        bar._wallet.color = SagaMenu.Gold;
        if (Campaign.Unlocked) bar.ShowBalance();
        else bar.CreateHubGauge();
        BattleHint.Wallet(plate);
        for (int i = 0; i < Expedition.Slots; i++)
        {
            int index = i;
            var slot = SagaHud.Image(plate.transform, "Supply" + i, null);
            slot.preserveAspect = true;
            BattleHint.Attach(slot);
            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = slot;
            button.onClick.AddListener(() => bar.Select(index));
            SagaHud.Place(slot.transform, .5f, .5f, 91, 91, (i - (Expedition.Slots - 1) * .5f) * 98, -108);
            bar._slots.Add(slot);
        }
        bar.UpdateBag();

        return bar;
    }

    private static TMP_Text Caption(Transform parent, string value, float size, float width, float height, float x, float y)
    {
        var label = SagaHud.Text(parent, value, size);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 22;
        label.fontSizeMax = size;
        SagaHud.Place(label.transform, .5f, .5f, width, height, x, y);
        return label;
    }

    private void ShowBalance()
    {
        if (_goal)
        {
            _goal.gameObject.SetActive(false);
            Destroy(_goal.gameObject);
            _goal = null;
        }
        SagaHud.Place(_coin, .5f, .5f, 64, 64, -88);
        SagaHud.Place(_wallet.transform, .5f, .5f, 166, 60, 36);
    }

    private void CreateHubGauge()
    {
        _goal = SagaMenu.Create(transform, "HubGauge");
        SagaMenu.Place(_goal);
        SagaHud.Place(_coin, .5f, .5f, 46, 46, -94, 10);
        SagaHud.Place(_wallet.transform, .5f, .5f, 76, 46, -33, 13);
        _wallet.fontSizeMax = 36;
        var target = Caption(_goal, Expedition.HubThreshold.ToString(), 36, 74, 46, 77, 13);
        target.name = "HubThreshold";
        target.color = new Color32(255, 115, 93, 255);
        var arrow = Caption(_goal, "/", 32, 32, 42, 20, 13);
        arrow.color = SagaMenu.Cream;
        var track = SagaHud.Image(_goal, "Track", null);
        track.color = new Color32(118, 39, 36, 255);
        SagaHud.Place(track.transform, .5f, .5f, 113, 12, 55, -22);
        var fill = SagaHud.Image(track.transform, "Progress", null);
        fill.color = new Color32(255, 77, 52, 255);
        _progress = fill.rectTransform;
        SagaHud.Place(_progress, 0, .5f, 113, 12);
        _progress.pivot = new Vector2(0, .5f);
        var label = Caption(_goal, DataBook.Text("Wallet.Hub", "До хаба"), 23, 103, 30, -62, -22);
        label.color = target.color;
    }

    private void LateUpdate()
    {
        if (_goal && Campaign.Unlocked)
        {
            ShowBalance();
            _wallet.fontSizeMax = 42;
        }
        if (_shownGold != Expedition.Gold)
        {
            _shownGold = Expedition.Gold;
            _wallet.text = _shownGold.ToString();
            if (_goal)
            {
                float filled = Mathf.Clamp01((float)_shownGold / Mathf.Max(1, Expedition.HubThreshold));
                _progress.localScale = new Vector3(filled, 1, 1);
            }
            _wallet.transform.DOPunchScale(Vector3.one * .12f, .27f, 2).SetLink(gameObject);
        }
    }

    internal void OfferRevival(System.Action revive, System.Action decline)
    {
        var shade = SagaHud.Image(_canvas, "LastChance", null);
        shade.color = new Color(0, 0, 0, .76f);
        shade.raycastTarget = true;
        SagaMenu.Place(shade.rectTransform);
        var panel = SagaHud.Image(shade.transform, "Choice", SagaArt.Card(true));
        SagaHud.Place(panel.transform, .5f, .5f, 1040, 588);
        var title = Caption(panel.transform, DataBook.Text("Revive.Title", "О нет, вы погибли!"), 65, 804, 86, 0, 156);
        title.color = SagaMenu.Gold;
        var hint = Caption(panel.transform, DataBook.Text("Revive.Info",
            "Посмотрите рекламу, чтобы возродиться на той же клетке со всеми красными сердцами. Один раз за вылазку."), 32, 800, 148, 0, 22);
        hint.textWrappingMode = TextWrappingModes.Normal;
        bool busy = false;
        void Close(System.Action action)
        {
            busy = true;
            shade.gameObject.SetActive(false);
            Destroy(shade.gameObject);
            action();
        }
        var accept = SagaHud.Button(panel.transform, "Revive", DataBook.Text("Revive.Ad", "Смотреть рекламу"), 0, () =>
        {
            if (busy) return;
            busy = true;
            YandexGameBridge.OfferHeal(earned =>
            {
                if (!this || !shade || !shade.gameObject.activeSelf || !busy) return;
                if (earned) Close(revive);
                else
                {
                    busy = false;
                    hint.text = DataBook.Text("Revive.Incomplete",
                        "Реклама не досмотрена. Можно попробовать ещё раз или завершить вылазку.");
                }
            });
        });
        var skip = SagaHud.Button(panel.transform, "EndRun", DataBook.Text("Revive.Skip", "Нет, к итогам"), 1,
            () => { if (!busy) Close(decline); });
        foreach (var button in new[] { accept, skip })
        {
            button.image.sprite = SagaArt.Plate(button == accept ? 0 : 7);
            SagaHud.Place(button.transform, .5f, .5f, 412, 113, button == accept ? -214 : 214, -139);
            var label = button.GetComponentInChildren<TMP_Text>();
            LessonCard.Readable(label, 33);
            SagaHud.Place(label.transform, .5f, .5f, 325, 78);
        }
    }

    internal static void ConfirmRestart(Transform canvas, System.Action accept)
    {
        if (canvas.Find("RestartPrompt"))
        {
            return;
        }
        if (BootStrap.GameInfoManager.Pack.Bag.Count == 0)
        {
            accept();
            return;
        }

        var dialog = HubUi.Dialog(canvas, "RestartPrompt");
        SagaMenu.Place(dialog.parent);
        SagaHud.Place(dialog, .5f, .5f, 970, 500);
        HubUi.Text(dialog, "Question", DataBook.Text("Restart.Question", "Завершить вылазку?"),
            49, 485, 100, 803, 74, SagaMenu.Gold, true);
        HubUi.Text(dialog, "Warning", DataBook.Text("Restart.Supplies",
            "Припасы из рюкзака пропадут. Оружие и доспехи на герое потеряют по 1 ед. прочности. Добыча останется у тебя."),
            36, 485, 217, 802, 163, HubUi.Pale, wrap: true);
        HubUi.Action(dialog, "ConfirmRestart", 7, DataBook.Text("SagaHud.05", "Начать заново"),
            284, 365, 388, 112, () =>
            {
                HubUi.Dismiss(dialog);
                accept();
            });
        HubUi.Action(dialog, "CancelRestart", 0, DataBook.Text("ExpeditionBar.10", "Отмена"),
            688, 365, 338, 112, () => HubUi.Dismiss(dialog));
    }

    internal static string LossSummary()
    {
        bool supplies = BootStrap.GameInfoManager.Pack.Bag.Count > 0;
        if (Expedition.Skin == null && Expedition.Axe == null)
        {
            return supplies ? DataBook.Text("ExpeditionBar.05", "Припасы из рюкзака потеряны.") : null;
        }
        return supplies
            ? DataBook.Text("Loot.WearAndBag", "Снаряжение −1 прочности. Припасы из рюкзака потеряны.")
            : DataBook.Text("Loot.Wear", "Надетое снаряжение потеряло 1 ед. прочности.");
    }

    internal static void Finish(Transform panel, int floor, RunIncome income, string status, MSManager winner = null)
    {
        if (winner)
        {
            ShowVictory(panel, winner);
            return;
        }
        BootStrap.MusicManager.PlayDefeat();
        panel.Find("DefeatSkull").gameObject.SetActive(true);
        var stage = panel.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "Score");
        int best = BootStrap.GameInfoManager.Pack.Journey.BestFloor;
        stage.text = DataBook.Format("Loot.Stage", $"Этаж {floor}    •    Рекорд {best}");
        stage.fontSize = 42;
        SagaHud.Place(stage.transform, .5f, .5f, 900, 56, 0, 208);
        if (!string.IsNullOrEmpty(status))
        {
            var gear = Caption(panel, status, 29, 940, 42, 0, -103);
            gear.name = "GearOutcome";
            gear.color = HubUi.Ember;
        }
        LayoutActions(panel);
        CountIncome(panel, income, YandexGameBridge.CanOfferHeal, false);
    }

    private static void ShowVictory(Transform panel, MSManager winner)
    {
        // Панель поражения в сцене имеет собственный размер. Коронация занимает весь холст.
        SagaMenu.Place(panel);
        DeepVictory.Show(panel, () => winner.ResolveVictory(true), () => winner.ResolveVictory(false));
    }

    private static void LayoutActions(Transform panel)
    {
        bool hub = Campaign.Unlocked;
        panel.Find("VisitHub").gameObject.SetActive(hub);
        PlaceButton(panel, "Button", hub ? -344 : -198);
        PlaceButton(panel, "Return", hub ? 344 : 198);
        if (hub) PlaceButton(panel, "VisitHub", 0);
    }

    private static void PlaceButton(Transform panel, string name, int x)
    {
        var action = panel.Find(name);
        SagaHud.Place(action, .5f, .5f, 337, 102, x, -339);
        var label = action.GetComponentInChildren<TMP_Text>();
        label.alignment = TextAlignmentOptions.Midline;
        label.enableAutoSizing = true;
        label.fontSizeMin = 27;
        label.fontSizeMax = 42;
        SagaHud.Place(label.transform, .5f, .5f, 218, 76);
    }

    internal static void CountIncome(Transform panel, RunIncome income, bool offer, bool won)
    {
        var record = BootStrap.GameInfoManager.Pack.Journey;
        // On the victory screen the runes are still in the bag until the final decision.
        int runeCount = won ? record.RunesGathered : record.LastRuneCount;
        int runeGold = won ? BootStrap.GameInfoManager.Pack.RuneValue(runeCount) : record.LastRuneGold;
        var rows = new List<(string title, int amount)>
        {
            (DataBook.Text("Loot.Enemies", "За врагов и боссов"), income.Enemies),
            (DataBook.Text("Loot.Rare", "Бонус за редких врагов"), income.Rare),
            (DataBook.Text("Loot.Lamp", "Убийства люстрой"), income.Lamp),
            (DataBook.Text("Loot.Heart", "Зачистка с одним сердцем"), income.Heart),
            (DataBook.Format("Loot.Runes", $"Собрано рун — {runeCount}"), runeGold),
            (DataBook.Text("Loot.Record", "За новые рекорды"), income.Record),
            (DataBook.Text("Loot.Treasures", "Карта „Сокровища“"), income.Treasures),
        };
        int other = income.Other;
        if (income.Quests != null)
        {
            foreach (var quest in income.Quests)
            {
                // Preserve previously earned currency without advertising a retired quest.
                if (!AchievementsManager.Instance.IsVisibleQuest(quest.Id))
                {
                    other += quest.Amount;
                    continue;
                }
                string name = DataBook.Text("ach." + quest.Id + ".description", DataBook.Text("Loot.Unknown", "Квест"));
                rows.Add((DataBook.Format("Loot.Quest", $"За квест «{name}»"), quest.Amount));
            }
        }
        if (other > 0) rows.Add((DataBook.Text("Loot.Other", "Из прежнего сохранения"), other));
        int gold = income.TotalGold(runeGold);
        offer &= !record.HubIntroduction && (gold > 0 || income.Gems > 0);
        var bar = SagaHud.Image(panel, "TotalGold", SagaArt.Plate(7));
        float width = offer ? 646 : 846;
        SagaHud.Place(bar.transform, .5f, .5f, width, 97, offer ? -169 : 0, -224);
        var coin = SagaHud.Image(bar.transform, "Gold", HubArt.Coin);
        SagaHud.Place(coin.transform, .5f, .5f, 58, 58, 65 - width / 2);
        string Total(int value) => DataBook.Format("ExpeditionBar.02", $"Золото за вылазку +{value}");
        float extra = income.Gems > 0 ? 145 : 0;
        var total = Caption(bar.transform, Total(0), 39, width - 146 - extra, 68, 28 - extra / 2, 0);
        total.name = "LootSummary";
        total.color = SagaMenu.Gold;
        TMP_Text stones = null;
        if (income.Gems > 0)
        {
            var gem = SagaHud.Image(bar.transform, "Gem", RareDrop.Gem);
            SagaHud.Place(gem.transform, .5f, .5f, 54, 54, width / 2 - 150);
            stones = Caption(bar.transform, "+" + income.Gems, 36, 90, 68, width / 2 - 79, 0);
            stones.name = "GemSummary";
            stones.color = HubUi.Frost;
        }

        var amounts = new List<(TMP_Text label, TMP_Text value, int amount)>();
        bool gearVisible = !won && panel.Find("GearOutcome");
        float window = won ? 182 : gearVisible ? 244 : 310;
        var view = HubUi.Box(panel, "Income", 0, 0, 872, window);
        SagaHud.Place(view, .5f, .5f, 872, window, 0, won ? 19 : gearVisible ? 49 : 15);
        var list = HubUi.Box(view, "Rows", 436, 0, 852, window);
        list.pivot = new Vector2(.5f, 1);
        float offset = 0;
        foreach (var (title, amount) in rows)
        {
            if (amount <= 0) continue;
            var label = Caption(list, title, 30, 660, 44, 0, 0);
            label.name = "Source";
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = false;
            float line = Mathf.Max(44, Mathf.Ceil(label.GetPreferredValues(title, 659, Mathf.Infinity).y) + 10);
            float y = -offset - line / 2;
            SagaHud.Place(label.transform, .5f, 1, 660, line, -86, y);
            var value = Caption(list, "+0", 30, 162, line, 0, 0);
            SagaHud.Place(value.transform, .5f, 1, 162, line, 335, y);
            value.name = "IncomeAmount";
            value.alignment = TextAlignmentOptions.MidlineRight;
            value.color = SagaMenu.Gold;
            amounts.Add((label, value, amount));
            offset += line;
        }
        list.sizeDelta = new Vector2(852, offset);
        if (offset > window)
        {
            SagaMenu.Art(view, null, true).color = new Color(0, 0, 0, .04f);
            view.gameObject.AddComponent<RectMask2D>();
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 55;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            float length = window * window / offset;
            var thumb = HubUi.Art(view, "Thumb", null, 867, length / 2, 7, length);
            thumb.color = SagaMenu.Gold;
            scroll.onValueChanged.AddListener(pos => thumb.rectTransform.anchoredPosition =
                new Vector2(867, -length / 2 - (window - length) * (1 - Mathf.Clamp01(pos.y))));
        }
        else list.anchoredPosition = new Vector2(436, (offset - window) * .5f);
        var buttons = panel.GetComponent<CanvasGroup>();
        bool credited = false;
        Button ad = null;
        TMP_Text caption = null;
        if (offer)
        {
            ad = SagaHud.Button(panel, "DoubleLoot", DataBook.Text("Loot.Double", "Награды ×2 за рекламу"), 0, Double);
            ad.image.sprite = SagaArt.Plate(0);
            SagaHud.Place(ad.transform, .5f, .5f, 324, 103, 337, -224);
            caption = ad.GetComponentInChildren<TMP_Text>();
            LessonCard.Readable(caption, 28);
            caption.color = SagaMenu.Gold;
            caption.textWrappingMode = TextWrappingModes.Normal;
            SagaHud.Place(caption.transform, .5f, .5f, 194, 80, 29);
            var bonus = SagaHud.Image(ad.transform, "Bonus", HubArt.Coin);
            bonus.preserveAspect = true;
            SagaHud.Place(bonus.transform, .5f, .5f, 54, 54, -98, 3);
            var glint = SagaHud.Image(bonus.transform, "Glint", DeathArt.Spark);
            SagaHud.Place(glint.transform, .5f, .5f, 43, 43, 12, 16);
            glint.transform.DOScale(.28f, .72f).SetLoops(-1, LoopType.Yoyo).SetLink(ad.gameObject);
            ad.gameObject.SetActive(false);
        }
        Tally(0, 0);

        // Replay the same rows after a rewarded video without replaying any economic events.
        void Tally(int extraGold, int extraGems)
        {
            buttons.interactable = false;
            total.text = Total(0);
            if (stones) stones.text = "+0";
            var tally = DOTween.Sequence().SetLink(panel.gameObject).AppendInterval(.16f);
            int awarded = 0;
            foreach (var (label, value, amount) in amounts)
            {
                label.alpha = value.alpha = 0;
                int before = awarded;
                int bonus = Mathf.Min(amount, extraGold);
                extraGold -= bonus;
                int target = amount + bonus;
                tally.Append(DOVirtual.Float(0, 1, .31f, t =>
                {
                    label.alpha = value.alpha = Mathf.Min(1, t * 2);
                    int part = (int)(target * (double)t);
                    value.text = "+" + part;
                    total.text = Total(before + part);
                }).SetEase(Ease.OutQuad));
                awarded += target;
            }
            if (stones)
            {
                tally.Append(DOVirtual.Float(0, 1, .23f,
                    t => stones.text = "+" + (int)((income.Gems + extraGems) * (double)t)));
            }
            tally.Append(bar.transform.DOPunchScale(Vector3.one * .035f, .28f, 2));
            tally.OnComplete(() =>
            {
                buttons.interactable = true;
                if (record.HubIntroduction && !won)
                {
                    Campaign.Unlock();
                    LayoutActions(panel);
                    HubUnlock.Show(panel);
                }
                else if (ad && !credited)
                {
                    ad.gameObject.SetActive(true);
                    ad.transform.DOScale(1, .28f).From(.82f).SetEase(Ease.OutBack).SetLink(ad.gameObject);
                }
            });
        }

        void Double()
        {
            if (!ad.IsInteractable() || credited) return;
            buttons.interactable = false;
            bool pending = true;
            YandexGameBridge.OfferHeal(earned =>
            {
                if (!panel || !ad || credited || !pending) return;
                pending = false;
                if (!earned)
                {
                    caption.text = DataBook.Text("Loot.Retry", "Повторить ×2");
                    buttons.interactable = true;
                    return;
                }
                credited = true;
                int added = BootStrap.GameInfoManager.Pack.Credit(gold);
                Campaign.CheckHubGoal();
                int before = record.Gems;
                Fellowship.CreditStones(income.Gems, false);
                caption.text = DataBook.Text("Loot.Doubled", "Удвоено");
                ad.interactable = false;
                YandexGameBridge.PublishRecord();
            Tally(added, record.Gems - before);
            });
        }
    }

    private void UpdateBag()
    {
        var bag = Expedition.Bag;
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].GetComponent<BattleHint>().Supply(i < bag.Count ? bag[i] : null);
            var icon = i < bag.Count ? HubArt.Icon(bag[i]) : HubArt.EmptySlot;
            if (_slots[i].sprite != icon)
            {
                _slots[i].sprite = icon;
                SagaSampling.Apply(_slots[i]);
            }
            _slots[i].color = i < bag.Count ? Color.white : new Color(1, 1, 1, .63f);
        }
    }

    private void Select(int slot)
    {
        if (!_hero.CanUseItem || _aim || _throwing)
        {
            return;
        }
        var bag = Expedition.Bag;
        if (slot >= bag.Count)
        {
            PickupEffect.Label(_hero.ThisMapSell, HubArt.EmptySlot, DataBook.Text("ExpeditionBar.06", "Пустой слот"));
            return;
        }
        var item = bag[slot];
        var build = _hero.Build;
        string title = item.Name;
        switch (item.Kind)
        {
            case GearKind.Armor:
                if (build.Ward >= build.WardLimit)
                {
                    PickupEffect.Label(_hero.ThisMapSell, HubArt.Icon(item), DataBook.Text("ExpeditionBar.08", "Броня полна"));
                    return;
                }
                build.AddArmor(item.Bonus);
                break;
            case GearKind.Immunity:
                build.Protect(item.Bonus);
                break;
            case GearKind.Power:
                build.Empower(DataBook.Int("potion.power", 3), item.Bonus);
                break;
            case GearKind.Bomb:
                Aim(slot, item);
                return;
            default:
                return;
        }
        Expedition.Use(slot);
        _hero.RefreshStatus();
        UpdateBag();
        PickupEffect.Label(_hero.ThisMapSell, HubArt.Icon(item), title);
        BootStrap.MusicManager.PlaySound("Pickup");
    }

    private IEnumerable<Enemy> Targets()
    {
        return _hero.Map.entitiesOnMap.OfType<Enemy>().Where(e => e && e.IsAlife && e.ThisMapSell);
    }

    private void Aim(int slot, GearItem item)
    {
        _aim = SagaHud.Image(_canvas, "BombAim", null);
        _aim.raycastTarget = true;
        _aim.color = new Color32(9, 6, 8, 82);
        _aim.rectTransform.anchorMin = Vector2.zero;
        _aim.rectTransform.anchorMax = Vector2.one;
        _aim.rectTransform.offsetMin = _aim.rectTransform.offsetMax = Vector2.zero;
        var shade = SagaHud.Image(_aim.transform, "Tray", null);
        shade.color = new Color32(7, 15, 17, 255);
        SagaHud.Place(shade.transform, .5f, 0, 1360, 164, 0, 82);
        var note = SagaHud.Image(_aim.transform, "ThrowPrompt", SagaArt.Plate(4));
        SagaHud.Place(note.transform, .5f, 0, 926, 119, -188, 85);
        Caption(note.transform, DataBook.Format("ExpeditionBar.09", $"Выбери врага   •   Урон {item.Bonus}   •   Радиус {DataBook.Int("bomb.radius", 1)}"),
            36, 846, 74, 0, 0);
        var cancel = SagaHud.Button(_aim.transform, "CancelBomb", DataBook.Text("ExpeditionBar.10", "Отмена"), 2, CancelAim);
        cancel.image.sprite = SagaArt.Plate(2);
        SagaHud.Place(cancel.transform, .5f, 0, 338, 119, 474, 85);
        // The bomb overlay intercepts all board clicks. Inspecting an ally keeps the throw pending.
        foreach (var cell in _hero.Map.Model.NumberDictMapCells.Values)
        {
            if (!cell.HasAlly || !cell.Helper.CanSwap || !cell.Helper.IsAlife) continue;
            var inspect = SagaHud.Image(_aim.transform, "InspectAlly", null);
            inspect.color = Color.clear;
            inspect.raycastTarget = true;
            var point = Camera.main.WorldToViewportPoint(cell.transform.position);
            SagaHud.Place(inspect.transform, point.x, point.y, 100, 92);
            inspect.gameObject.AddComponent<Button>().onClick.AddListener(() => Allies.Inspect(_hero.Map, cell.Helper));
            break;
        }
        foreach (var target in Targets())
        {
            var badge = SagaHud.Image(_aim.transform, "Target-" + target.ThisMapSell.Number, HubArt.Icon(item));
            badge.raycastTarget = true;
            badge.preserveAspect = true;
            var point = Camera.main.WorldToViewportPoint(target.ThisMapSell.transform.position);
            SagaHud.Place(badge.transform, point.x, point.y, 73, 73, 0, 44);
            badge.transform.DOScale(1.13f, .35f).SetLoops(-1, LoopType.Yoyo).SetLink(badge.gameObject);
            var button = badge.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => ThrowAsync(slot, item, target).Forget());
        }
    }

    private void CancelAim()
    {
        if (_aim && !_throwing)
        {
            Destroy(_aim.gameObject);
        }
    }

    private async UniTask ThrowAsync(int slot, GearItem item, Enemy target)
    {
        if (!_aim || _throwing || !_hero.CanUseItem || !target || !target.IsAlife || !Expedition.Use(slot))
        {
            return;
        }
        _throwing = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        UpdateBag();
        var center = target.ThisMapSell;
        int radius = DataBook.Int("bomb.radius", 1);
        var victims = Targets().Where(e => FlatHexGrid.Distance((e.ThisMapSell.X, e.ThisMapSell.Y),
            (center.X, center.Y)) <= radius).ToArray();
        foreach (Transform child in _aim.transform)
        {
            child.gameObject.SetActive(false);
        }
        _aim.color = Color.clear;
        var bomb = new GameObject("FlyingBomb").AddComponent<SpriteRenderer>();
        bomb.transform.SetParent(center.transform, true);
        SagaArt.Fit(bomb, HubArt.Icon(item), .54f, .54f, 121);
        bomb.transform.position = _hero.transform.position;
        await bomb.transform.DOJump(center.transform.position, .96f, 1, .36f).SetLink(bomb.gameObject).AsyncWaitForCompletion();
        if (!this || !bomb)
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Break");
        for (int i = 0; i < 12; i++)
        {
            var spark = new GameObject("Burst").AddComponent<SpriteRenderer>();
            spark.transform.SetParent(center.transform, false);
            SagaArt.Fit(spark, HubArt.Rune(1), .31f, .31f, 112);
            Vector3 delta = Quaternion.Euler(0, 0, i * 30) * Vector3.right * (radius + .38f);
            spark.transform.DOMove(center.transform.position + delta, .28f).SetLink(spark.gameObject);
            spark.DOFade(0, .34f).SetLink(spark.gameObject).OnComplete(() => Destroy(spark.gameObject));
        }
        Destroy(bomb.gameObject);
        await UniTask.WhenAll(victims.Select(e => BattleSkills.HeroDamage(e, item.Bonus)).ToArray());
        if (!this)
        {
            return;
        }
        _throwing = false;
        CancelAim();
        _hero.EndItemTurn();
    }
}

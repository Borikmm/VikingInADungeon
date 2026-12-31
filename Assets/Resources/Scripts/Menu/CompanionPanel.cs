using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

public static class CompanionPanel
{
    private static Color Turquoise => new Color32(132, 255, 227, 255);

    public static void Show(Transform canvas, int id, Action refresh)
    {
        if (!Fellowship.Recruited(id) || canvas.Find("CompanionPanel"))
        {
            return;
        }

        var shade = HubUi.Art(canvas, "CompanionPanel", null, 960, 540, 1920, 1080);
        shade.color = new Color32(2, 12, 17, 247);
        shade.raycastTarget = true;
        var page = HubUi.Box(shade.transform, "Story", 960, 540, 1540, 986);
        var title = HubUi.Plate(page, "Title", 0, 770, 102, 900, 146);
        HubUi.Text(title, "Name", Fellowship.Name(id), 76, 450, 72, 709, 98, SagaMenu.Gold, true);
        HubUi.Art(page, "PortraitFrame", SagaArt.Card(true), 349, 517, 570, 665, false);
        var face = HubUi.Art(page, "Face", Fellowship.Portrait(id), 349, 503, 440, 484);
        face.transform.DOLocalMoveY(face.transform.localPosition.y + 10, .96f)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(face.gameObject);
        HubUi.Glint(page, 525, 335);
        var level = HubUi.Text(page, "Level", "", 43, 349, 780, 424, 72, SagaMenu.Gold);
        var panel = HubUi.Art(page, "StatsFrame", null, 1060, 455, 820, 539, false);
        panel.color = new Color32(190, 132, 60, 255);
        var inset = HubUi.Art(page, "StatsPaper", null, 1060, 455, 813, 532, false);
        inset.color = new Color32(5, 37, 38, 255);
        foreach (float y in new[] { 451f, 648f })
        {
            HubUi.Art(page, "Rule", null, 1060, y, 770, 3, false).color = new Color32(174, 143, 88, 225);
            HubUi.Art(page, "Star", HubArt.Star, 1060, y, 26, 26);
        }
        var line = id switch
        {
            0 => DataBook.Text("CompanionPanel.01", "«Кто кого спас — ещё вопрос! Дай знак, и я приму удар на себя.»"),
            1 => DataBook.Text("CompanionPanel.02", "«Зови, если станет жарко. Мои стрелы достанут врага издали.»"),
            _ => DataBook.Text("CompanionPanel.03", "«…»")
        };
        HubUi.Text(page, "Voice", line, 41, 1060, 269, 772, 133, SagaMenu.Cream, wrap: true);
        var hint = id switch
        {
            0 => DataBook.Text("CompanionPanel.04", "Бьётся топором вблизи. Броня смягчает удары."),
            1 => DataBook.Text("CompanionPanel.05", "Вдали стреляет из лука. Вплотную и с пустым колчаном бьёт ножом."),
            _ => DataBook.Text("CompanionPanel.06", "Призывай на каждом этаже. Карта «Сила Роджера» усиливает его до конца вылазки.")
        };
        HubUi.Text(page, "Skill", hint, 36, 1060, 388, 793, 111, Turquoise, wrap: true);
        var stats = HubUi.Text(page, "Stats", "", 39, 1060, 551, 805, 186, Color.white, wrap: true);
        HubUi.Art(page, "Gold", HubArt.Coin, 840, 685, 58, 58);
        var wallet = HubUi.Text(page, "Wallet", "", 41, 950, 685, 161, 65, SagaMenu.Gold);
        HubUi.Art(page, "Gem", Allies.Gem, 1130, 685, 62, 62);
        var gems = HubUi.Text(page, "Gems", "", 41, 1240, 685, 161, 65, Turquoise);
        HubUi.Cross(page, "LeaveCompanion", 1422, 98, () =>
        {
            UnityEngine.Object.Destroy(shade.gameObject);
            refresh?.Invoke();
        });
        RectTransform costs = null;
        UnityEngine.UI.Button take = null, buy = null;
        take = HubUi.Action(page, "TakeCompanion", 0, "", 1060, 909, 760, 111, () =>
        {
            Fellowship.Select(Fellowship.Selected == id ? -1 : id);
            Draw();
        });
        buy = HubUi.Action(page, "UpgradeCompanion", 4, "", 1060, 790, 760, 109, () =>
        {
            if (Fellowship.Upgrade(id))
            {
                face.transform.DOPunchScale(Vector3.one * .12f, .34f, 3).SetLink(face.gameObject);
                Draw();
            }
        });
        page.DOScale(1, .26f).From(.83f).SetEase(Ease.OutBack).SetLink(page.gameObject);
        Draw();

        void Draw()
        {
            int rank = Fellowship.Level(id);
            bool more = rank < Fellowship.MaxLevel;
            string Number(int n, int next) => more && n != next ? $"{n} → <color=#97FFD7>{next}</color>" : n.ToString();
            level.text = DataBook.Format("CompanionPanel.08", $"Уровень {rank} / {Fellowship.MaxLevel}");
            string hearts = Number(Fellowship.HpAt(id, 0), Fellowship.HpAt(id, 1));
            string power = Number(Fellowship.AttackAt(id, 0), Fellowship.AttackAt(id, 1));
            string block = Number(Fellowship.Defense(id), Fellowship.BlockAt(id, 1));
            string turns = Number(Fellowship.Cooldown(id), Fellowship.DelayAt(id, 1));
            string details = "";
            if (id == 0)
            {
                details = DataBook.Format("CompanionPanel.10", $"Броня  {block}") + "\n";
            }
            else if (id == 1)
            {
                string knife = Number(Fellowship.KnifeDamage(Fellowship.AttackAt(id, 0)),
                    Fellowship.KnifeDamage(Fellowship.AttackAt(id, 1)));
                details = DataBook.Format("CompanionPanel.Archer", $"Нож  {knife}      Стрелы  {Fellowship.ArrowLimit}") + "\n";
            }
            stats.text = DataBook.Format("CompanionPanel.09", $"Здоровье  {hearts}      Атака  {power}") +
                "\n" + details + DataBook.Format("CompanionPanel.11", $"Этажей между призывами  {turns}");
            wallet.text = Expedition.Gold.ToString();
            gems.text = Fellowship.Stones.ToString();
            take.GetComponentInChildren<TMP_Text>().text = Fellowship.Selected == id
                ? DataBook.Text("CompanionPanel.12", "В отряде  ·  Оставить в хабе")
                : DataBook.Text("CompanionPanel.13", "Взять в вылазку");
            int price = Fellowship.Cost(id);
            int stones = Fellowship.Gems(id);
            buy.interactable = more && price <= Expedition.Gold && stones <= Fellowship.Stones;
            var caption = buy.transform.Find("Caption").GetComponent<TMP_Text>();
            caption.text = more ? DataBook.Text("CompanionPanel.Raise", "Повысить")
                : DataBook.Text("CompanionPanel.15", "Высший уровень");
            caption.rectTransform.anchoredPosition = new Vector2(more ? 200 : 380, -54);
            caption.rectTransform.sizeDelta = new Vector2(more ? 310 : 620, 77);
            if (costs)
            {
                costs.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(costs.gameObject);
            }
            if (more)
            {
                costs = HubUi.Box(buy.transform, "Costs", 540, 54, 340, 70);
                HubUi.Price(costs, stones > 0 ? 85 : 170, 35, price);
                if (stones > 0)
                {
                    HubUi.Price(costs, 252, 35, stones, true);
                }
            }
        }
    }
}

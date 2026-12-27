using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class RuneChoice
{
    private readonly Transform _root;
    private readonly Map _map;
    private int _answer = -1;

    private RuneChoice(Player player, string title, string tip)
    {
        _map = player.Map;
        var shade = SagaHud.Image(GameObject.Find("Canvas").transform, "RuneChoice", null);
        shade.color = new Color(.02f, .04f, .06f, .89f);
        shade.raycastTarget = true;
        SagaMenu.Place(shade.transform);
        _root = shade.transform;
        var banner = SagaHud.Image(_root, "Title", SagaArt.Frame(1));
        SagaHud.Place(banner.transform, .5f, .5f, 775, 132, 0, 248);
        Label(_root, title, 53, 642, 0, 248);
        Label(_root, tip, 34, 1110, 0, 137);
        var cancel = SagaHud.Button(_root, "Cancel", DataBook.Text("Field.Decline", "Отказаться"), 1,
            () => _answer = 0);
        SagaHud.Place(cancel.transform, .5f, .5f, 436, 98, 0, -235);
        SagaHud.Place(cancel.transform.GetChild(0), .5f, .5f, 356, 78);
        _root.DOScale(1, .14f).From(.95f).SetLink(shade.gameObject);
    }

    private static void Label(Transform parent, string text, float size, float width, float x, float y)
    {
        var label = SagaHud.Text(parent, text, size);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 22;
        label.fontSizeMax = size;
        SagaHud.Place(label.transform, .5f, .5f, width, size * 1.6f, x, y);
    }

    private void Option(int id, int count, bool strike, string caption, bool enabled, bool linked = false)
    {
        int spacing = Mathf.Min(437, 1460 / count);
        var button = SagaHud.Button(_root, "Rune " + id, "", 0, () => _answer = id);
        button.interactable = enabled;
        var rect = button.transform;
        SagaHud.Place(rect, .5f, .5f, spacing - 14, 197, (id - (count + 1) * .5f) * spacing, -35);
        BattleHint.Rune(button.image, strike, choice: true);
        var symbol = SagaHud.Image(rect, "Rune", HubArt.Rune(strike ? 1 : 2));
        symbol.preserveAspect = true;
        SagaHud.Place(symbol.transform, .5f, .5f, 102, 102, 0, 30);
        if (linked)
        {
            var flame = SagaHud.Image(rect, "Fire", FieldArt.Fire);
            SagaHud.Place(flame.transform, .5f, .5f, 55, 55, 38, 40);
        }
        Label(rect, caption, 33, spacing - 70, 0, -48);
        if (!enabled)
        {
            button.gameObject.AddComponent<CanvasGroup>().alpha = .46f;
        }
    }

    private async UniTask<int> WaitAsync()
    {
        var floor = _map.Events;
        await UniTask.WaitUntil(() => !_map || !_root || _map.Events != floor || _answer >= 0);
        if (_root)
        {
            Object.Destroy(_root.gameObject);
        }
        return _answer;
    }

    internal static async UniTask<FloorPickup> GatherAsync(Player player, IReadOnlyList<FloorPickup> items)
    {
        var choice = new RuneChoice(player, DataBook.Text("Field.Gather", "Дальний сбор"),
            Temple.KeepsTwinRune
                ? DataBook.Text("Temple.Twin", "Вторая огненная руна останется на поле.")
                : DataBook.Text("Field.ChooseRune", "Выбери руну. Если она горит, вторая погаснет."));
        for (int i = 0; i < items.Count; i++)
        {
            bool strike = items[i].Kind == FloorObject.Power;
            choice.Option(i + 1, items.Count, strike,
                strike ? DataBook.Text("Field.Strike", "Удар") : DataBook.Text("Field.Shield", "Щит"),
                true, items[i].Linked);
        }
        int answer = await choice.WaitAsync();
        return answer > 0 ? items[answer - 1] : null;
    }

    internal static async UniTask<FloorObject?> ExchangeAsync(Player player)
    {
        var build = player.Build;
        int red = build.StrikeRunes;
        int blue = build.ShieldRunes;
        var choice = new RuneChoice(player, DataBook.Text("Field.Forge", "Кузница"),
            DataBook.Format("Field.Exchange", $"Один обмен. В запасе руны удара ×{red}, щита ×{blue}."));
        choice.Option(1, 2, false, DataBook.Text("Field.ToShield", "2 удара → 1 щит"),
            red >= 2 && blue < RunBuild.RuneCapacity);
        choice.Option(2, 2, true, DataBook.Text("Field.ToStrike", "2 щита → 1 удар"),
            blue >= 2 && red < RunBuild.RuneCapacity);
        return (await choice.WaitAsync()) switch
        {
            1 => FloorObject.Power,
            2 => FloorObject.Shield,
            _ => null
        };
    }
}

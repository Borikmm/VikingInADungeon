using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

internal sealed class GuardianCharges
{
    private readonly TMP_Text _pickup;
    private readonly List<(Image socket, Image shield)> _slots = new();
    private readonly ShieldHint _hint;
    private int _ready = -1;

    public GuardianCharges(TMP_Text pickup)
    {
        _pickup = pickup;
        Transform row = pickup.transform.parent;
        row.GetChild(0).gameObject.SetActive(false);
        row.GetComponent<Image>().raycastTarget = true;
        _hint = row.gameObject.AddComponent<ShieldHint>();
        pickup.text = DataBook.Text("QuestPanel.04", "Щит");
        SagaHud.Place(row, 0, 1, 309, 86, 171, -394);
        SagaHud.Place(pickup.transform, .5f, .5f, 98, 65, -81);
    }

    public void Display(RunBuild build, float height)
    {
        int capacity = build.MaxArmor;
        int ready = build.ArmorPoints;
        _hint.Refresh(build);
        while (_slots.Count < capacity)
        {
            var socket = SagaHud.Image(_pickup.transform.parent, "Socket" + _slots.Count, TreeArt.Ring(false, false));
            var shield = SagaHud.Image(socket.transform, "Charge", GuardianShield.Icon);
            shield.useSpriteMesh = true;
            shield.gameObject.SetActive(false);
            _slots.Add((socket, shield));
        }

        float pitch = Mathf.Min(110, 160f / Mathf.Max(capacity, 1));
        float size = Mathf.Min(height * .78f, pitch - 3);
        for (int i = 0; i < _slots.Count; i++)
        {
            var (socket, shield) = _slots[i];
            socket.gameObject.SetActive(i < capacity);
            float offset = 48 + (i - (capacity - 1) * .5f) * pitch;
            SagaHud.Place(socket.transform, .5f, .5f, size, size, offset);

            // Layout may refresh during a hit. Only animate a change of charge.
            shield.rectTransform.sizeDelta = new Vector2(size, size);
            if ((i < ready) != (i < _ready))
            {
                Animate(shield, i < ready);
            }
        }
        _ready = ready;
    }

    private static void Animate(Image shield, bool restored)
    {
        var rect = shield.rectTransform;
        rect.DOKill();
        shield.gameObject.SetActive(true);
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        shield.color = Color.white;
        var motion = DOTween.Sequence().SetTarget(rect).SetLink(shield.gameObject);
        if (restored)
        {
            rect.localScale = Vector3.one * .35f;
            motion.Append(rect.DOScale(1, .3f).SetEase(Ease.OutBack));
            return;
        }

        motion.Append(rect.DOScale(1.13f, .07f))
            .Append(rect.DOAnchorPos(new Vector2(12, -33), .22f).SetEase(Ease.InQuad))
            .Join(rect.DOLocalRotate(new Vector3(0, 0, -90), .22f))
            .Join(rect.DOScale(.48f, .22f))
            .Join(shield.DOFade(0, .22f).SetEase(Ease.InQuad))
            .OnComplete(() => shield.gameObject.SetActive(false));
    }
}

internal sealed class ShieldHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal static string Title => DataBook.Text("BattleHint.Guardian", "Щит Стража");
    internal static string DropRule(bool eachBlock) => eachBlock
        ? DataBook.Text("PathGuide.Lure", "После каждого блока падает отдельный щит.")
        : DataBook.Text("PathGuide.10", "После последнего блока щит падает.");

    private (int Ready, int Capacity, int Power, bool Full, bool Lure) _state;
    private ForgeHint _note;

    internal void Refresh(RunBuild build)
    {
        var state = (build.ArmorPoints, build.MaxArmor, build.BlockPower, build.FullBlock, build.DropsEachBlock);
        if (state == _state) return;
        _state = state;
        if (_note)
        {
            _note.Hide();
            OnPointerEnter(null);
        }
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (_note) return;
        _note = ForgeHint.Open(transform, "ShieldHint", ForgeHint.Anchor.Status);
        _note.Closed += () => _note = null;
        string details = _state.Full ? DataBook.Text("PathGuide.Bastion3", "Щит полностью блокирует удар.") :
            DataBook.Format("BattleHint.Block", $"Каждый блок снижает урон от одного удара на {_state.Power}.");
        details += " " + DropRule(_state.Lure);
        string status = DataBook.Format("BattleHint.Blocks", $"Осталось блоков — {_state.Ready} из {_state.Capacity}");
        _note.Describe(Title, GuardianShield.Icon, TalentText.Emphasize(details), status, disabled: _state.Ready == 0);
    }

    public void OnPointerExit(PointerEventData data) => OnDisable();

    private void OnDisable()
    {
        if (_note) _note.Hide();
    }
}

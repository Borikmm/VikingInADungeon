using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class TreasureLock : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform _lock;
    private RectTransform _shackle;
    private Sprite _steel;
    private Sprite _gold;
    private Tween _hover;
    private bool _pointed;
    private readonly RectTransform[] _sparks = new RectTransform[12];

    public Button Init(UnityEngine.Events.UnityAction open)
    {
        var hit = SagaMenu.Art((RectTransform)transform, null, true);
        hit.color = Color.clear;
        var button = gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(open);

        _lock = SagaMenu.Create(transform, "Padlock");
        SagaHud.Place(_lock, .5f, .5f, 340, 335, 0, 66);
        var sheet = Resources.Load<Texture2D>("Saga/Lock");
        _steel = Sprite.Create(sheet, new Rect(.20f * sheet.width, .53f * sheet.height,
            .59f * sheet.width, .47f * sheet.height), Vector2.one * .5f);
        _gold = Sprite.Create(sheet, new Rect(.06f * sheet.width, 0, .88f * sheet.width,
            .46f * sheet.height), Vector2.one * .5f);
        _shackle = SagaHud.Image(_lock, "Shackle", _steel).rectTransform;
        var body = SagaHud.Image(_lock, "Body", _gold);
        SagaHud.Place(body.transform, .5f, .5f, 340, 177, 0, -75);
        var ribbon = SagaHud.Image(transform, "Prompt", SagaArt.Frame(1));
        SagaHud.Place(ribbon.transform, .5f, .5f, 590, 134, 0, -207);
        SagaHud.Place(SagaHud.Text(ribbon.transform, DataBook.Text("TreasureLock.01", "Нажми на замок"), 56).transform, .5f, .5f, 460, 110);
        for (int i = 0; i < _sparks.Length; i++)
        {
            var spark = SagaHud.Image(transform, "Spark", DeathArt.Spark);
            spark.color = i % 2 == 0 ? SagaMenu.Gold : SagaMenu.Cream;
            var size = i % 3 == 0 ? 75 : 40;
            _sparks[i] = spark.rectTransform;
            SagaHud.Place(_sparks[i], .5f, .5f, size, size);
        }
        return button;
    }

    public void ResetLock()
    {
        _pointed = false;
        foreach (var spark in _sparks)
        {
            spark.localScale = Vector3.zero;
        }
        _hover?.Kill();
        _lock.localScale = Vector3.one;
        _lock.localRotation = Quaternion.identity;
        _shackle.pivot = new Vector2(.13f, .1f);
        _shackle.localRotation = Quaternion.identity;
        _shackle.sizeDelta = new Vector2(228, 182);
        _shackle.anchoredPosition = new Vector2(-84, 6);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _pointed = true;
        if (GetComponent<Button>().interactable)
        {
            Animate();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _pointed = false;
        if (GetComponent<Button>().interactable)
        {
            Animate();
        }
    }

    public void Animate()
    {
        _hover?.Kill();
        _hover = DOTween.Sequence().SetLink(gameObject)
            .Append(_lock.DOScale(_pointed ? 1.14f : 1.04f, .23f))
            .Join(_lock.DOLocalRotate(Vector3.forward * (_pointed ? 7 : 2), .21f))
            .Append(_lock.DOLocalRotate(Vector3.back * (_pointed ? 7 : 2), .29f))
            .Append(_lock.DOLocalRotate(Vector3.zero, .25f))
            .Join(_lock.DOScale(_pointed ? 1.07f : 1f, .25f))
            .AppendInterval(_pointed ? .05f : .45f)
            .SetLoops(-1);
    }

    public Sequence Open()
    {
        _hover?.Kill();
        var animation = DOTween.Sequence()
            .Append(_lock.DOScale(.88f, .09f))
            .Join(_lock.DOLocalRotate(Vector3.zero, .09f))
            .Append(_shackle.DOLocalRotate(Vector3.forward * 33, .24f).SetEase(Ease.OutBack))
            .Join(_lock.DOScale(1.05f, .19f))
            .AppendInterval(.09f)
            .Append(_lock.DOScale(.01f, .13f).SetEase(Ease.InQuad));

        for (int i = 0; i < _sparks.Length; i++)
        {
            var spark = _sparks[i];
            float angle = (i + .5f) * 2 * Mathf.PI / _sparks.Length;
            var direction = new Vector2(Mathf.Cos(angle) * 320, Mathf.Sin(angle) * 211);
            var centre = new Vector2(0, 38);
            spark.anchoredPosition = centre + direction * .32f;
            float start = .12f + i % 3 * .04f;
            animation.Insert(start, spark.DOAnchorPos(centre + direction, .4f).SetEase(Ease.OutCirc));
            animation.Insert(start, spark.DOScale(1, .2f).SetLoops(2, LoopType.Yoyo));
        }
        return animation;
    }

    private void OnDestroy()
    {
        _hover?.Kill();
        Destroy(_steel);
        Destroy(_gold);
    }
}

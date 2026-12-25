using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class XPBar : MonoBehaviour
{
    public int XP;
    private int _startXp;


    public int Armor = 0;


    public int StartXP => _startXp;


    [SerializeField] GameObject XPImagePrefub;


    /// <summary>
    /// Список сердец
    /// </summary>
    private Queue<Heart> _images = new();

    private readonly List<Image> _emptyHearts = new();
    private GridLayoutGroup _grid;
    private TMP_Text _count;
    private readonly List<Image> _armorHearts = new();
    private TMP_Text _armorCount;
    private int _ward;
    private int _capacity;

    public void DisplayWard(int amount, int capacity)
    {
        if (!_count || (_ward == amount && _capacity == capacity))
        {
            return;
        }

        bool damaged = amount < _ward;
        _ward = amount;
        _capacity = capacity;
        int slots = Mathf.Max(amount, capacity);
        bool show = slots > 0;
        var plate = _count.transform.parent;
        if (!_armorCount)
        {
            _armorCount = SagaHud.Text(plate, "", 36);
            _armorCount.name = "WardCount";
            _armorCount.font = SagaHud.Readable;
            _armorCount.fontStyle = FontStyles.Bold;
            _armorCount.color = new Color32(120, 236, 255, 255);
            _armorCount.alignment = TextAlignmentOptions.Midline;
            SagaHud.Place(_armorCount.transform, 0, .5f, 105, 45, 443, -35);
        }

        _armorCount.gameObject.SetActive(show);
        _armorCount.text = $"+{amount}";
        SagaHud.Place(_count.transform, 0, .5f, 105, show ? 60 : 84, 443, show ? 21 : 0);
        SagaHud.Place(transform, 0, .5f, 295, show ? 68 : 102, 240, show ? 20 : 0);
        while (_armorHearts.Count < slots)
        {
            _armorHearts.Add(SagaHud.Image(plate, "WardHeart", RewardArt.Armor));
        }
        float stride = Mathf.Min(44f, 290f / Mathf.Max(slots, 1));
        for (int i = 0; i < _armorHearts.Count; i++)
        {
            var heart = _armorHearts[i];
            heart.gameObject.SetActive(i < slots);
            heart.color = i < amount ? Color.white : new Color32(103, 134, 168, 180);
            float x = 240 + (i - (slots - 1) * .5f) * stride;
            SagaHud.Place(heart.transform, 0, .5f, stride - 2, stride - 2, x, -36);
        }
        if (damaged && show)
        {
            _armorCount.transform.DOKill();
            _armorCount.transform.DOPunchScale(Vector3.one * .35f, .31f, 2).SetLink(_armorCount.gameObject);
        }
        RefreshHud();
    }

    private bool _isInit = false;

    public void BindHud(TMP_Text count)
    {
        _count = count;
        _grid = GetComponent<GridLayoutGroup>();
        _grid.childAlignment = TextAnchor.MiddleCenter;
        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.spacing = new Vector2(4, 2);
        RefreshHud();
    }

    private void RefreshHud()
    {
        if (!_grid)
        {
            return;
        }

        if (_count)
        {
            _count.text = $"{XP}/{_startXp}";
        }

        // Keep the heart positions fixed when taking damage, even across a row break.
        int rows = _startXp > 6 ? 2 : 1;
        int columns = Mathf.Max(1, Mathf.CeilToInt((float)_startXp / rows));
        float available = ((RectTransform)transform).rect.width - _grid.spacing.x * (columns - 1);
        float size = Mathf.Min(rows == 1 ? 62 : 49, available / columns);
        if (_capacity > 0 || _ward > 0)
        {
            size = Mathf.Min(rows == 1 ? 56 : 33, size);
        }
        _grid.constraintCount = columns;
        _grid.cellSize = new Vector2(size, size);

        int missing = _startXp - XP;
        while (_emptyHearts.Count < missing)
        {
            var empty = SagaHud.Image(transform, "LostHeart", SagaArt.Item(8));
            empty.preserveAspect = true;
            empty.color = new Color32(66, 150, 155, 255);
            var rim = empty.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color32(159, 173, 132, 255);
            rim.effectDistance = new Vector2(1.7f, -1.7f);
            _emptyHearts.Add(empty);
        }
        for (int i = 0; i < _emptyHearts.Count; i++)
        {
            var empty = _emptyHearts[i];
            empty.gameObject.SetActive(i < missing);
            if (i < missing)
            {
                empty.transform.SetAsLastSibling();
            }
        }
    }


    public void PlusMaxXP(int xp)
    {
        _startXp += xp;
        Heal(xp);
    }

    public void ResetInit()
    {
        _isInit = false;

        for (int i = 0; i < XP; i++)
        {
            DestroyXPImage();
        }
    }

    public void SetXp(int xp)
    {
        if (_isInit) return;


        XP = xp;
        _startXp = xp;

        for (int i = 0; i < XP; i++)
        {
            SpawnXPImage();
        }
        _isInit = true;
        RefreshHud();
    }

    private void SpawnXPImage()
    {
        // Object pool
        var heart = BootStrap.ObjectsPool.GetObject<Heart>();
        if (heart == null)
        {
            heart = Instantiate(XPImagePrefub);
            //heart.GetComponent<Heart>().Init();

        }
        var heartScript = heart.GetComponent<Heart>();
        foreach (var image in heart.GetComponentsInChildren<Image>(true))
        {
            image.sprite = SagaArt.Item(8);
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
        }

        heartScript.ResetHeart(1 + Armor);

        _images.Enqueue(heartScript);

        heart.transform.SetParent(transform, false);
        heart.transform.localScale = Vector3.one;
    }

    private void DestroyXPImage()
    {
        BootStrap.ObjectsPool.SetObject(_images.Peek().gameObject);

        _images.Dequeue();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="damage"></param>
    public void GetDamage(int damage)
    {
        var getDamage = damage;

        if (Armor > 0)
        {
            bool next = true;
            Heart heart = null;
            for (int i = 0; i < damage && XP > 0; i++)
            {
                if (next)
                {
                    heart = _images.Peek();
                    next = false;
                }
                var result = heart.GetDamage();

                if (!result)
                {
                    next = true;
                    DestroyXPImage();
                    XP--;
                }
            }

        }
        else
        {
            if (Armor < 0)
            {
                getDamage *= 1 - Armor;
            }


            if (XP - getDamage <= 0)
            {
                // Вот тут убери - 1
                getDamage = XP;
                //getDamage = XP - 1;
            }

            for (int j = 0; j < getDamage; j++)
            {
                DestroyXPImage();
            }

            XP -= getDamage;
        }
        RefreshHud();
    }

    public void Heal(int col)
    {
        if (col < 0) return;

        if (XP + col <= _startXp)
        {
            for (int j = 0; j < col; j++)
            {
                SpawnXPImage();
            }
            XP += col;
            RefreshHud();
        }
        // Полное исцеление
        else
        {
            RestoreXP();
        }


        if (Armor > 0)
        {
            SetHeartArmor();
        }
    }


    public void SetHeartArmor()
    {
        foreach (var item in _images)
        {
            item.ResetHeart(1 + Armor);
        }
    }

    public void SetHeartArmor(int armor)
    {
        foreach (var item in _images)
        {
            item.ResetHeart(1 + armor);
        }
    }

    /// <summary>
    /// Полное исцеление
    /// </summary>
    public void RestoreXP()
    {
        var diference = _startXp - XP;

        for (int j = 0;j < diference;j++)
        {
            SpawnXPImage();
        }

        XP = _startXp;
        RefreshHud();

        if (Armor > 0)
        {
            SetHeartArmor();
        }
    }
}


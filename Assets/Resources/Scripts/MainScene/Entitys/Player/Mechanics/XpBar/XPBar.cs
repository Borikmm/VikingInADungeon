using System.Collections.Generic;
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


    private bool _isInit = false;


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

        if (Armor > 0)
        {
            SetHeartArmor();
        }
    }
}


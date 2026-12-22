
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

public class QuizzManager : MonoBehaviour
{
    [SerializeField] private GameObject _windowPrefub;
    private GameObject tooltipInstance; // Экземпляр окна


    public static QuizzManager Instance;


    private bool isTooltipActive = false;
    private RectTransform tooltipTransform;
    private TMP_Text tooltipText;
    private TMP_Text tooltipTextName;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            CreateTooltip();
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }


    }

    public void HideTooltip()
    {
        if (tooltipInstance != null)
        {
            tooltipInstance.SetActive(false);
            isTooltipActive = false;
        }
    }

    private void Update()
    {
        if (isTooltipActive && tooltipInstance.activeSelf)
        {
            // Проверяем, вышел ли курсор за границы подсказки
            if (!RectTransformUtility.RectangleContainsScreenPoint(tooltipTransform, Input.mousePosition, Camera.main))
            {
                HideTooltip();
            }
        }
    }


    public void ShowQuizzWindow(Vector3 position, string text, string name)
    {
        if (tooltipInstance == null)
        {
            return;
        }

        tooltipInstance.SetActive(true);
        tooltipText.text = text;
        tooltipTextName.text = name;
        // Преобразуем позицию мыши в локальные координаты UI
        Vector2 anchoredPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(transform as RectTransform, position, Camera.main, out anchoredPos);
        tooltipTransform.anchoredPosition = anchoredPos;
        isTooltipActive = true;
    }

    private void CreateTooltip()
    {
        if (_windowPrefub == null)
        {
            Debug.LogError("Tooltip Prefab не назначен!");
            return;
        }

        // Создаём экземпляр окна
        tooltipInstance = Instantiate(_windowPrefub, transform);
        tooltipTransform = tooltipInstance.GetComponent<RectTransform>();
        tooltipText = tooltipInstance.transform.GetChild(0).GetComponent<TMP_Text>();
        tooltipTextName = tooltipInstance.transform.GetChild(1).GetComponent<TMP_Text>();

        tooltipInstance.SetActive(false); // По умолчанию скрываем
    }

}


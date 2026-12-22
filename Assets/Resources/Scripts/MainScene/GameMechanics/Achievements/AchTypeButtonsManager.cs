using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AchTypeButtonsManager : MonoBehaviour
{
    [SerializeField] List<AchievementTypeInfoHolder> _buttons;

    private Dictionary<string, AchievementTypeInfoHolder> _buttonsDict;

    public Dictionary<string, AchievementTypeInfoHolder> Buttons => _buttonsDict;


    private AchievementsManager _achievementsManager;

    private Color _defaultColor = new Color(0.03137255f, 0.03137255f, 0.1568628f);

    private string _buttonNow = "Common";

    public void Init(AchievementsManager manager)
    {
        _achievementsManager = manager;

        _buttonsDict = new Dictionary<string, AchievementTypeInfoHolder>();

        foreach (var button in _buttons)
        {
            _buttonsDict[button.name] = button;
        }

        // Устанавливаем обработчики событий для каждой кнопки
        foreach (AchievementTypeInfoHolder button in _buttons)
        {
            button.GetComponent<Button>().onClick.AddListener(() => IsPressedButton(button));
        }

        //CheckAvaluable();
        _achievementsManager.ShowTypeAch(_buttonsDict[_buttonNow]);

        _achievementsManager.EnablePanel(false);
    }

    public void IsPressedButton(AchievementTypeInfoHolder button)
    {
        var oldButton = _buttonsDict[_buttonNow];

        // Если уже есть выделенная кнопка, сбрасываем ее цвет
        if (_buttonNow != null)
        {
            oldButton.GetComponent<Image>().color = _defaultColor;
        }

        // Устанавливаем новую выделенную кнопку
        _buttonNow = button.name;
        button.GetComponent<Image>().color = button.GetComponent<Button>().colors.selectedColor;


        _achievementsManager.ShowTypeAch(button);
    }


    private void CheckAvaluable()
    {
        if (!AchievementsManager.Instance.CheckAchievement("ArcherPlayerClass"))
        {
            _buttonsDict["Archer"].gameObject.SetActive(false);
        }
    }

}


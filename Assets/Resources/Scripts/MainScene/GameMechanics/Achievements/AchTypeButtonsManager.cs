using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AchTypeButtonsManager : MonoBehaviour
{
    [SerializeField] private List<AchievementTypeInfoHolder> _buttons;

    private AchievementsManager _achievementsManager;

    public void Init(AchievementsManager manager)
    {
        _achievementsManager = manager;
        GetComponent<GridLayoutGroup>().enabled = false;
        SagaMenu.Place(transform, .15f, .732f, .85f, .851f);

        float columns = HeroRoster.Archer ? 3f : 2f;
        foreach (var category in _buttons)
        {
            if (!HeroRoster.Archer && category.name == nameof(AchievementType.Archer))
            {
                category.gameObject.SetActive(false);
                continue;
            }
            var (index, label) = category.name switch
            {
                nameof(AchievementType.Warrior) => (1, DataBook.Text("AchTypeButtonsManager.01", "Викинг")),
                nameof(AchievementType.Archer) => (2, DataBook.Text("AchTypeButtonsManager.02", "Лучник")),
                _ => (0, DataBook.Text("AchTypeButtonsManager.03", "Общие"))
            };
            var rect = SagaMenu.Place(category.transform, index / columns + .007f, 0, (index + 1) / columns - .007f, 1);
            SagaMenu.Action(rect, label, 1);
            var button = category.GetComponent<Button>();
            button.colors = ColorBlock.defaultColorBlock;
            button.onClick.AddListener(() => IsPressedButton(category));
        }

        _achievementsManager.EnablePanel(false);
        IsPressedButton(_buttons.Find(category => category.name == nameof(AchievementType.Common)));
    }

    public void IsPressedButton(AchievementTypeInfoHolder button)
    {
        if (!button.gameObject.activeSelf) return;
        foreach (var category in _buttons)
        {
            category.GetComponent<Image>().sprite = SagaArt.Frame(category == button ? 0 : 1);
        }
        _achievementsManager.ShowTypeAch(button);
    }
}

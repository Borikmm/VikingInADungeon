using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StepMenager : MonoBehaviour
{
    [SerializeField] private TMP_Text _text1;
    [SerializeField] private Image _panel;
    [SerializeField] private Image _skip;

    private TMP_Text _action;

    private void Awake()
    {
        SagaMenu.Place(transform, .265f, .86f, .805f, .998f);
        SagaMenu.Art(SagaMenu.Place(_panel.transform, 0, -.047f, 1, 1.047f), SagaArt.Frame(1));
        SagaMenu.Art(SagaMenu.Place(_skip.transform, .808f, .879f, .996f, .98f), SagaArt.Frame(0), true);
        SagaMenu.Label(SagaMenu.Place(_skip.GetComponentInChildren<TMP_Text>().transform,
            .13f, .09f, .87f, .91f), "Пропустить", 45, SagaMenu.Cream);

        SagaMenu.Label(SagaMenu.Place(_text1.transform, .135f, .495f, .865f, .848f), "", 45, SagaMenu.Gold);
        _text1.enableAutoSizing = false;
        _text1.fontSize = 45;
        _text1.alignment = TextAlignmentOptions.Midline;
        _text1.textWrappingMode = TextWrappingModes.NoWrap;
        _action = SagaHud.Text(transform, "", 46);
        _action.name = "NextAction";
        _action.alignment = TextAlignmentOptions.Midline;
        SagaMenu.Place(_action.transform, .135f, .148f, .865f, .501f);
    }

    private void Hint(string context, string action)
    {
        _text1.text = context;
        _action.text = action;
    }

    public void ShowStart()
    {
        Hint("Нажми на викинга,", "затем на клетку с точкой.");
    }

    public void ShowAxe()
    {
        Hint("Сердца — твоё здоровье.", "Встань на клетку с топором.");
        var health = transform.parent.GetComponentInChildren<XPBar>();
        if (health)
        {
            health.transform.DOScale(1.09f, .22f).SetLoops(4, LoopType.Yoyo).SetLink(health.gameObject);
        }
    }

    public void ShowHealthRisk()
    {
        Hint("Нет сердец — бой окончен.", "Встань на клетку с топором.");
    }

    public void ShowEnemy()
    {
        Hint("Враг ходит после тебя.", "Шагни к скелету.");
    }

    public void ShowAttack()
    {
        Hint("Выбери «Удар»,", "затем нажми на скелета.");
    }

    public void ShowExit()
    {
        Hint("На 20-м этаже победи босса!", "Дойди до лестницы.");
    }
}

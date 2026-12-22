using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StepMenager : MonoBehaviour
{
    [SerializeField] private TMP_Text _text1;
    [SerializeField] private Image _panel;
    [SerializeField] private Image _skip;

    private void Awake()
    {
        _panel.sprite = SagaArt.Frame(1);
        _skip.sprite = SagaArt.Frame(0);

        var skipText = _skip.GetComponentInChildren<TMP_Text>();
        _text1.font = skipText.font = SagaHud.Font;
        _text1.color = skipText.color = new Color32(255, 232, 184, 255);
    }

    public void ShowStart()
    {
        _text1.text = "Нажми на викинга, затем на клетку рядом.";
    }

    public void ShowAxe()
    {
        _text1.text = "Дойди до топора. Встань на его клетку.";
    }

    public void ShowEnemy()
    {
        _text1.text = "Враг ходит после тебя. Сделай шаг к нему.";
    }

    public void ShowAttack()
    {
        _text1.text = "Враг рядом! Выбери удар и нажми на врага.";
    }

    public void ShowExit()
    {
        _text1.text = "Выход открыт. Дойди до лестницы.";
    }
}

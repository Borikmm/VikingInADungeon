
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QuizzObject : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private string tooltipText = DataBook.Text("QuizzObject.01", "Описание предмета"); // Текст подсказки
    private string tooltipTextName = DataBook.Text("QuizzObject.02", "Имя предмета"); // Текст подсказки
    private Coroutine tooltipCoroutine;
    [SerializeField] private Image _image;
    [SerializeField] private Outline _outline;

    private bool _hidden = false;


    public void SetImage(Sprite image)
    {
        _image.sprite = image;
    }

    public void SetText(string text)
    {
        tooltipText = text;
    }

    public void SetName(string text)
    {
        tooltipTextName = text;
    }


    public void SetHidden(Sprite image)
    {
        _image.sprite = image;
        _hidden = true;
    }


    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_hidden) return;

        _outline.enabled = true;
        tooltipCoroutine = StartCoroutine(ShowTooltipWithDelay());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_hidden) return;

        _outline.enabled = false;
        if (tooltipCoroutine != null)
        {
            StopCoroutine(tooltipCoroutine);
        }
    }

    private IEnumerator ShowTooltipWithDelay()
    {
        yield return new WaitForSeconds(2f); // Ждём 2 секунды перед показом
        QuizzManager.Instance.ShowQuizzWindow(Input.mousePosition, tooltipText, tooltipTextName);
    }
}


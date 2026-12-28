
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QuizzObject : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private string tooltipText;
    private string tooltipTextName;
    private bool _hasText;
    private bool _hasName;
    private Coroutine tooltipCoroutine;
    [SerializeField] private Image _image;
    [SerializeField] private Outline _outline;

    private bool _hidden = false;


    private void Awake()
    {
        // An inactive reward can receive either override before its first activation.
        if (!_hasText)
        {
            tooltipText = DataBook.Text("QuizzObject.01", "Описание предмета");
        }
        if (!_hasName)
        {
            tooltipTextName = DataBook.Text("QuizzObject.02", "Имя предмета");
        }
    }

    public void SetImage(Sprite image)
    {
        _image.sprite = image;
    }

    public void SetText(string text)
    {
        _hasText = true;
        tooltipText = text;
    }

    public void SetName(string text)
    {
        _hasName = true;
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

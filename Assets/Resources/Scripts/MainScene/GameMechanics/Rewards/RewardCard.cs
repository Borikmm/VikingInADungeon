
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RewardCard : MonoBehaviour
{
    [SerializeField] TMP_Text _name;
    [SerializeField] TMP_Text _description;
    [SerializeField] Image _image;
    [SerializeField] Image _bg;

    private BaseReward _reward;
    public void SetReward(BaseReward reward)
    {
        _reward = reward;
        _image.sprite = reward.Sprite;
        _description.text = reward.Description;
        _name.text = reward.Name;
        ChangeColorCard(reward.CardColor);
    }


    private void ChangeColorCard(Color color)
    {
        //var button = _bg.GetComponent<Button>();
        //ColorBlock colors = button.colors; // Получаем текущий ColorBlock
        //colors.normalColor = color; // Изменяем только normalColor
        //button.colors = colors; // Применяем обратно
        _bg.color = color;
    }

    public void MouseDown()
    {
        BootStrap.EventBus.Raise(new PlayerChouseReward(_reward));
    }
}


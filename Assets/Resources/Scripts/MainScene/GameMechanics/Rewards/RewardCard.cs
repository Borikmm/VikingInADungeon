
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
        GetComponent<GridLayoutGroup>().enabled = false;
        SagaHud.Place(_image.transform, 0.5f, 0.5f, 155, 155, 0, 139);
        SagaHud.Place(_name.transform, 0.5f, 0.5f, 384, 78, 0, 17);
        SagaHud.Place(_description.transform, 0.5f, 0.5f, 366, 207, 0, -118);
        _name.font = _description.font = SagaHud.Font;
        _name.alignment = _description.alignment = TextAlignmentOptions.Center;
        _image.sprite = reward.Sprite;
        _image.preserveAspect = true;
        _name.enableAutoSizing = _description.enableAutoSizing = true;
        _name.fontSizeMin = _description.fontSizeMin = 20;
        _name.fontSizeMax = 48;
        _description.fontSizeMax = 34;
        _name.color = new Color32(255, 213, 133, 255);
        _description.color = Color.white;
        _description.text = reward.Description;
        _name.text = reward.Name;
        _bg.sprite = SagaArt.Card(reward.CardColor.g > reward.CardColor.r && reward.CardColor.g > reward.CardColor.b);
        _bg.type = Image.Type.Simple;
        _bg.color = Color.white;
    }


    public void MouseDown()
    {
        BootStrap.EventBus.Raise(new PlayerChouseReward(_reward));
    }
}


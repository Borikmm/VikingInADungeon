using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AchievementUIItem : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Transform rewardsIconsGrid;
    [SerializeField] private GameObject rewardIconPrefub;
    [SerializeField] private Sprite hiddenSprite;



    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private GameObject overlay;

    public void Setup(AchievementData achievement, float currentProgress, bool isBar)
    {
        icon.sprite = achievement.icon;
        float progressValue = currentProgress / achievement.maxProgress;


        if (isBar )
        {
            progressBar.value = progressValue;
            progressText.text = $"{currentProgress} / {achievement.maxProgress}";
        }

        //titleText.text = achievement.title;
        descriptionText.text = achievement.description;
        if (progressValue != 1 )
        {
            overlay.SetActive(true);
        }
        else
        {
            overlay.SetActive(false);
        }

        if (achievement.rewards.Count > 0)
        {
            foreach (var item in achievement.rewards)
            {
                var reward = Instantiate(rewardIconPrefub, rewardsIconsGrid);

                var script = reward.GetComponent<QuizzObject>();


                if (progressValue == 1f)
                {
                    script.SetImage(item.icon);
                    script.SetText(item.description);
                    script.SetName(item.reward_name);
                }
                else
                {
                    if (!item.hidden)
                    {
                        script.SetImage(item.icon);
                        script.SetText(item.description);
                        script.SetName(item.reward_name);
                    }
                    else
                    {
                        script.SetHidden(hiddenSprite);
                    }
                }
            }
        }



    }
}
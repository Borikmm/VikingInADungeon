using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SagaMenu;

internal static class SoundSettings
{
    private const int Step = 10;
    private const string LastVolume = "PreviousSoundPercent";

    internal static void InRun(Transform menu)
    {
        if (menu.Find("SoundSettings"))
        {
            return;
        }

        BootStrap.MusicManager.PlaySound("Button");
        var page = Place(Create(menu, "SoundSettings"));
        Art(page, SagaArt.Background(false), true);
        Label(Place(Create(page, "Heading"), .2f, .73f, .8f, .92f),
            DataBook.Text("SagaMenu.06", "Настройки"), 94, Gold);
        Install(page, .54f);
        var back = Place(Create(page, "SoundBack"), .35f, .20f, .65f, .34f);
        Action(back, DataBook.Text("SagaMenu.23", "Назад"), 1);
        back.GetComponent<Button>().onClick.AddListener(() => Object.Destroy(page.gameObject));
    }

    internal static void Install(Transform page, float bottom)
    {
        var row = Place(Create(page, "Volume"), .236f, bottom, .764f, bottom + .158f);
        var toggle = Place(Create(row, "Sound"), .154f, 0, .846f, 1);
        var state = Action(toggle, "", 0, false);
        state.font = SagaHud.Readable;
        state.fontSizeMax = 48;
        state.fontStyle = FontStyles.Bold;
        var decor = Place(Create(page, "Decor"), .281f, bottom - .143f, .719f, bottom - .012f);
        var caption = Action(decor, "", 0, false);
        caption.font = SagaHud.Readable;
        // The menu page starts inactive. Give TMP a base size before its first Awake
        // so LoadDefaultSettings keeps these bounds and the single-line layout.
        caption.fontSize = 35;
        caption.fontSizeMin = 28;
        caption.fontSizeMax = 35;
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        caption.fontStyle = FontStyles.Bold;
        var down = Adjust("Quieter", "−", 0);
        var up = Adjust("Louder", "+", .85f);
        int percent = Mathf.RoundToInt(Mathf.Clamp01(PlayerPrefs.GetFloat("SoundVolume", 1f)) * 100);
        decor.GetComponent<Button>().onClick.AddListener(() =>
        {
            DungeonDecor.Visible = !DungeonDecor.Visible;
            BootStrap.MusicManager.PlaySound("Button");
            Refresh();
        });
        Refresh();
        toggle.GetComponent<Button>().onClick.AddListener(() =>
            Change(percent > 0 ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(LastVolume, 100), 1, 100)));
        down.onClick.AddListener(() => Change(percent - Step));
        up.onClick.AddListener(() => Change(percent + Step));

        Button Adjust(string name, string sign, float x)
        {
            var control = Place(Create(row, name), x, .09f, x + .15f, .91f);
            var label = Action(control, sign, 1, false);
            control.GetComponent<Image>().sprite = SagaArt.Plate(6);
            label.font = SagaHud.Readable;
            label.fontSizeMax = 76;
            label.color = Cream;
            label.fontStyle = FontStyles.Bold;
            return control.GetComponent<Button>();
        }

        void Change(int next)
        {
            percent = Mathf.Clamp(next, 0, 100);
            if (percent > 0)
            {
                PlayerPrefs.SetInt(LastVolume, percent);
            }
            BootStrap.MusicManager.SetVolume(percent / 100f);
            BootStrap.MusicManager.PlaySound("Button");
            Refresh();
        }

        void Refresh()
        {
            caption.text = DungeonDecor.Visible
                ? DataBook.Text("Decor.On", "Декор подземелья · вкл")
                : DataBook.Text("Decor.Off", "Декор подземелья · выкл");
            decor.GetComponent<Image>().sprite = SagaArt.Frame(DungeonDecor.Visible ? 0 : 1);
            state.text = percent == 0 ? DataBook.Text("SagaMenu.13", "Звук выключен") :
                DataBook.Format("sound17.level", $"Звук · {percent}%");
            toggle.GetComponent<Image>().sprite = SagaArt.Frame(percent == 0 ? 1 : 0);
            down.interactable = percent > 0;
            up.interactable = percent < 100;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class LoadingScreen : MonoBehaviour
{
    private RectTransform _ring;
    private Image _fill;
    private TMP_Text _percentage;
    private int _shown = -1;

    internal static LoadingScreen Show()
    {
        var root = new GameObject("LoadingScreen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var screen = root.AddComponent<LoadingScreen>();
        screen.Draw();
        return screen;
    }

    // Same drawing and layout as the initial browser load. See Planes/Concepts/loading.cjs.
    private void Draw()
    {
        var background = Picture("LoadingBackdrop", 0, 912, 12, 100, 100);
        SagaMenu.Place(background.rectTransform);
        background.raycastTarget = true;
        for (int i = 0; i < 4; i++)
        {
            bool right = (i & 1) != 0;
            bool bottom = (i & 2) != 0;
            var corner = Picture("Corner", 1, 704, 12, 188, 188).rectTransform;
            SagaHud.Place(corner, right ? 1 : 0, bottom ? 0 : 1, 188, 188, right ? -126 : 126, bottom ? 126 : -126);
            corner.localScale = new Vector3(right ? -1 : 1, bottom ? -1 : 1, 1);
        }

        _ring = Picture("RuneRing", 2, 0, 0, 416, 416, 100).rectTransform;
        Picture("Longship", 3, 428, 12, 264, 264, 100);
        var title = SagaHud.Text(transform, DataBook.Text("Loading.Caption", "Загрузка"), 68);
        SagaHud.Place(title.transform, .5f, .5f, 740, 88, 0, -160);
        Picture("Rail", 4, 428, 292, 568, 76, -248);
        _fill = Picture("Progress", 5, 484, 406, 456, 20, -248);
        _fill.type = Image.Type.Filled;
        _fill.fillMethod = Image.FillMethod.Horizontal;
        _fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        _percentage = SagaHud.Text(transform, "", 41);
        _percentage.name = "Percentage";
        _percentage.font = SagaHud.Readable;
        _percentage.fontStyle = FontStyles.Bold;
        _percentage.color = new Color32(255, 206, 83, 255);
        SagaHud.Place(_percentage.transform, .5f, .5f, 220, 64, 0, -320);
        Display(0f);
    }

    private Image Picture(string key, int index, int x, int top, int width, int height, int offset = 0)
    {
        var sprite = SagaArt.Slice("Loading", index, new Rect(x, 512 - top - height, width, height), 1024, 512);
        var image = SagaHud.Image(transform, key, sprite);
        SagaHud.Place(image.transform, .5f, .5f, width, height, 0, offset);
        return image;
    }

    internal void Display(float progress)
    {
        int next = Mathf.FloorToInt(Mathf.Clamp01(progress) * 100f);
        if (next > _shown)
        {
            _shown = next;
            _fill.fillAmount = next / 100f;
            _percentage.SetText("{0}%", next);
        }
    }

    private void Update()
    {
        _ring.Rotate(0, 0, -100 * Time.unscaledDeltaTime);
    }

    internal void Close()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}

using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ArcherSeal : Graphic
{
    // Each strip follows the silhouette in Saga/Menu.png, in pixels from the top left.
    private static readonly (int y, int left, int right)[][] Strips =
    {
        new[] // Hood, scarf, torso
        {
            (254, 1524, 1532), (271, 1527, 1553), (280, 1510, 1563),
            (280, 1393, 1563), (295, 1326, 1558), (311, 1296, 1537),
            (331, 1282, 1514), (359, 1268, 1510), (387, 1290, 1535),
            (403, 1322, 1545), (450, 1294, 1546), (469, 1314, 1560),
            (492, 1293, 1578), (522, 1269, 1612), (548, 1266, 1613),
            (567, 1272, 1640), (595, 1260, 1672), (625, 1241, 1672),
            (659, 1220, 1672), (728, 1236, 1672), (760, 1266, 1661),
            (778, 1341, 1644), (828, 1271, 1624), (861, 1253, 1598),
            (896, 1242, 1560), (909, 1272, 1542), (941, 1282, 1385)
        },
        new[] { (267, 1441, 1473), (280, 1393, 1510) },
        new[] // Quiver
        {
            (320, 1558, 1579), (347, 1549, 1658), (371, 1544, 1672),
            (420, 1544, 1662), (445, 1546, 1640), (470, 1554, 1644),
            (513, 1600, 1626), (547, 1611, 1619)
        },
        new[] // Bow and hand
        {
            (163, 1218, 1232), (174, 1210, 1246), (186, 1226, 1253),
            (215, 1236, 1260), (240, 1231, 1259), (263, 1223, 1254),
            (351, 1172, 1219), (401, 1157, 1206), (450, 1149, 1202),
            (505, 1149, 1209), (530, 1163, 1205), (548, 1164, 1205),
            (567, 1143, 1227), (600, 1136, 1230), (630, 1140, 1225),
            (658, 1163, 1221), (685, 1163, 1228), (698, 1149, 1208),
            (774, 1151, 1206), (827, 1162, 1213), (885, 1186, 1230),
            (941, 1217, 1246)
        },
        new[] { (243, 1252, 1260), (624, 1252, 1260) },
        new[] { (895, 1252, 1260), (941, 1252, 1260) }
    };

    private GameObject _hint;

    internal static ArcherSeal Create(Transform buttons)
    {
        var area = SagaMenu.Place(SagaMenu.Create(buttons, "ArcherSeal"));
        var seal = area.gameObject.AddComponent<ArcherSeal>();
        seal.raycastTarget = false;
        seal.color = new Color32(0, 10, 15, 134);

        var button = SagaMenu.Place(SagaMenu.Create(area, "ArcherLock"), .812f, .286f, .926f, .49f);
        var icon = SagaMenu.Place(SagaMenu.Create(button, "Icon"), .08f, .08f, .92f, .92f);
        var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 1;
        SagaMenu.Padlock(icon);

        var hint = SagaMenu.Place(SagaMenu.Create(area, "ArcherHint"), .66f, .016f, .997f, .272f);
        SagaMenu.Art(hint, SagaArt.Frame(1));
        var title = SagaMenu.Place(SagaMenu.Create(hint, "Title"), .13f, .61f, .87f, .916f);
        SagaMenu.Label(title, DataBook.Text("SagaMenu.18", "Лучник"), 54, SagaMenu.Gold);
        var description = SagaMenu.Place(SagaMenu.Create(hint, "Description"), .148f, .16f, .852f, .606f);
        int floor = DataBook.Int("rescue.first", 25);
        var text = SagaMenu.Label(description, DataBook.Format("ArcherSeal.Hint",
            $"С {floor}-го этажа ищи пленника. Победи цепного пса и освободи Лучника."), 32, SagaMenu.Cream);
        text.font = SagaHud.Readable;
        text.fontStyle = FontStyles.Bold;
        seal._hint = hint.gameObject;
        HubUi.Bind(button, () =>
        {
            icon.DOKill();
            icon.localRotation = Quaternion.identity;
            icon.DOPunchRotation(new Vector3(0, 0, 12), .36f, 6).SetLink(area.gameObject);
            seal._hint.SetActive(!seal._hint.activeSelf);
        });
        return seal;
    }

    internal void Refresh()
    {
        _hint.SetActive(false);
        gameObject.SetActive(!AchievementsManager.Instance.CheckReward("PlayerArcher"));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float scaleX = rect.width / 1672;
        float scaleY = rect.height / 941;
        foreach (var strip in Strips)
        {
            for (int i = 0; i < strip.Length; i++)
            {
                var row = strip[i];
                float y = rect.yMax - row.y * scaleY;
                int index = mesh.currentVertCount;
                mesh.AddVert(new Vector3(rect.xMin + row.left * scaleX, y), color, Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMin + row.right * scaleX, y), color, Vector2.zero);
                if (i > 0)
                {
                    mesh.AddTriangle(index - 2, index - 1, index);
                    mesh.AddTriangle(index, index - 1, index + 1);
                }
            }
        }
    }
}

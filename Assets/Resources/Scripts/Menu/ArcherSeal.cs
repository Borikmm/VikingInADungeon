using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ArcherSeal : Graphic
{
    // Pixel coordinates on the 1672 × 941 menu background. The bow meets the hand at the grip.
    private static readonly Vector2[] Silhouette =
    {
        new(1217, 941), new(1182, 885), new(1159, 827), new(1147, 765), new(1147, 695),
        new(1160, 689), new(1163, 659), new(1140, 636), new(1136, 587), new(1143, 564),
        new(1162, 549), new(1162, 526), new(1147, 505), new(1149, 453), new(1157, 401),
        new(1172, 351), new(1220, 260), new(1234, 225), new(1230, 192), new(1210, 174),
        new(1217, 161), new(1235, 162), new(1252, 180), new(1261, 217), new(1257, 252),
        new(1217, 351), new(1204, 401), new(1201, 457), new(1210, 507), new(1204, 545),
        new(1227, 563), new(1231, 601), new(1227, 623), new(1240, 631), new(1261, 595),
        new(1265, 563), new(1263, 530), new(1276, 504), new(1315, 474), new(1290, 452),
        new(1297, 422), new(1318, 398), new(1288, 392), new(1297, 378), new(1276, 375),
        new(1263, 354), new(1291, 349), new(1275, 326), new(1301, 326), new(1290, 308),
        new(1300, 289), new(1312, 305), new(1327, 288), new(1442, 264), new(1475, 264),
        new(1520, 275), new(1517, 246), new(1545, 256), new(1568, 282), new(1558, 307),
        new(1519, 337), new(1542, 376), new(1555, 321), new(1571, 338), new(1586, 313),
        new(1601, 341), new(1628, 312), new(1629, 337), new(1653, 324), new(1649, 354),
        new(1662, 345), new(1659, 368), new(1672, 363)
    };

    private static readonly Vector2[] LowerBow =
    {
        new(1246, 941), new(1225, 874), new(1207, 802), new(1204, 742), new(1208, 710),
        new(1229, 741), new(1268, 763), new(1300, 758), new(1343, 711), new(1323, 773),
        new(1288, 793), new(1233, 882), new(1246, 904)
    };

    private static readonly Vector2[] Cape =
    {
        new(1672, 411), new(1641, 448), new(1655, 466), new(1621, 548), new(1652, 564), new(1672, 584)
    };

    private ForgeHint _hint;

    internal static ArcherSeal Create(Transform buttons)
    {
        var area = SagaMenu.Place(SagaMenu.Create(buttons, "ArcherSeal"));
        var seal = area.gameObject.AddComponent<ArcherSeal>();
        seal.raycastTarget = false;

        var button = SagaMenu.Place(SagaMenu.Create(area, "ArcherLock"), .812f, .286f, .926f, .49f);
        var icon = SagaMenu.Place(SagaMenu.Create(button, "Icon"), .08f, .08f, .92f, .92f);
        var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 1;
        SagaMenu.Padlock(icon);

        HubUi.Bind(button, () =>
        {
            icon.DOKill();
            icon.localRotation = Quaternion.identity;
            icon.DOPunchRotation(new Vector3(0, 0, 12), .36f, 6).SetLink(area.gameObject);
            if (seal._hint)
            {
                seal._hint.Hide();
                return;
            }
            seal._hint = ForgeHint.Open(button, "ArcherHint", ForgeHint.Anchor.Lock);
            seal._hint.transform.SetParent(area, false);
            seal._hint.Closed += () => seal._hint = null;
            seal._hint.Describe(DataBook.Text("SagaMenu.18", "Лучник"), SagaArt.Portrait(1),
                DataBook.Text("ArcherSeal.Hint", "говорят, лучники тоже заходят в это подземелье, чтобы покорить его..."));
        });
        return seal;
    }

    internal void Refresh()
    {
        if (_hint) _hint.Hide();
        gameObject.SetActive(!AchievementsManager.Instance.CheckReward("PlayerArcher"));
    }

    protected override void OnDisable()
    {
        if (_hint) _hint.Hide();
        base.OnDisable();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        MenuOutline.Draw(mesh, rect, Silhouette);
        MenuOutline.Draw(mesh, rect, LowerBow);
        MenuOutline.Draw(mesh, rect, Cape);
    }
}

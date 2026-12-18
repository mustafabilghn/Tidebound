using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>Reklamla hızlı alım düğmesi ve penceresi (bkz. QuickUpgrade).</summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Film şeridi ve ortasında oynat üçgeni: üstte ve altta beşer delikli bant, yanlarda iki dikme.
        private static Sprite FilmIcon() => HarborAssets.Icon("ui_film", 128, p =>
        {
            float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
            bool solid = false;
            if (ay >= 0.46f && ay <= 0.86f && ax <= 0.97f)
            {
                // Dış köşeler yuvarlak.
                solid = ax <= 0.80f || ay <= 0.69f || new Vector2(ax - 0.80f, ay - 0.69f).magnitude <= 0.17f;
                if (ay >= 0.585f && ay <= 0.735f)
                    for (int i = -2; i <= 2; i++)
                        if (Mathf.Abs(p.x - i * 0.345f) <= 0.075f)
                            solid = false;
            }
            else if (ay < 0.46f)
            {
                // Dikmeler; banda birleştikleri köşeler hafif yuvarlak.
                float outside = Mathf.Max(0.56f - ax, ax - 0.76f);
                solid = outside <= 0f || ay > 0.40f && outside < 0.06f && new Vector2(0.06f - outside, ay - 0.40f).magnitude >= 0.06f;
                if (p.x >= -0.27f && p.x <= 0.34f && ay <= 0.31f * (0.34f - p.x) / 0.61f) solid = true;
            }

            return new Color(1f, 1f, 1f, solid ? 1f : 0f);
        });

        private QuickUpgrade BuildQuickUpgrade(Aquarium aquarium, HarborPlayer player)
        {
            Sprite film = FilmIcon();

            // ---- Sol üstte, dişlinin altında (kitapla dişli arasındaki boşluk kadar aşağıda); pencereler açılınca onlar da örter.
            Transform screen = hud.transform;
            Image open = ui.Image("ReklamDugmesi", screen, new Vector2(0f, 1f), new Vector2(28f, -352f), new Vector2(92f, 92f), ui.Panel,
                HarborUi.Ink);
            open.raycastTarget = true;
            Image icon = ui.Image("Film", open.transform, Middle, new Vector2(0f, 8f), new Vector2(60f, 60f), film, HarborHud.GoldColor);
            ui.Text("Tus", open.transform, Middle, new Vector2(0f, -30f), new Vector2(86f, 28f), "R", 22f,
                new Color(1f, 1f, 1f, 0.8f));
            open.transform.SetSiblingIndex(screen.Find("AyarDugmesi").GetSiblingIndex() + 1);
            Button openButton = ButtonOn(open);

            // ---- Pencere (ayarların altında, reklam ekranının altında)
            Canvas canvas = OverlayCanvas("ReklamTeklifi", 550);
            RectTransform panel = Stretch("Panel", canvas.transform);
            Image dim = ui.Image("Karartma", panel, Middle, Vector2.zero, Vector2.zero, ui.Panel, new Color(0.01f, 0.04f, 0.08f, 0.66f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;
            Image cover = ui.Image("Kapak", panel, Middle, Vector2.zero, new Vector2(840f, 640f), ui.Panel, MenuBack);
            cover.raycastTarget = true;
            ui.Text("Baslik", panel, Middle, new Vector2(0f, 258f), new Vector2(760f, 80f), "Free Upgrade", 58f, Color.white);
            ui.Image("Film", panel, Middle, new Vector2(0f, 150f), new Vector2(128f, 128f), film, HarborHud.GoldColor);
            TextMeshProUGUI name = ui.Text("Ad", panel, Middle, new Vector2(0f, 42f), new Vector2(760f, 66f), "Big Basket", 50f,
                HarborHud.GoldColor);
            HarborUi.Fit(name, 28f);
            TextMeshProUGUI worth = ui.Text("Deger", panel, Middle, new Vector2(0f, -18f), new Vector2(760f, 46f), "Worth 8 Gold", 32f,
                HarborHud.FishColor);
            TextMeshProUGUI info = ui.Text("Aciklama", panel, Middle, new Vector2(0f, -100f), new Vector2(760f, 100f),
                "Watch a short ad to get it now,\nor buy it with gold at its spot.", 32f, Color.white);
            HarborUi.Fit(info, 20f);

            // İki düğme aynı boyda, renkte ve yazıda: reklam izlememek de bir o kadar kolay.
            Button watch = TextButton(panel, new Vector2(-185f, -234f), new Vector2(330f, 82f), "Watch Ad", 38f, MenuButton,
                out TextMeshProUGUI watchLabel);
            watchLabel.rectTransform.anchoredPosition = new Vector2(28f, 0f);
            watchLabel.rectTransform.sizeDelta = new Vector2(250f, 74f);
            ui.Image("Film", watch.transform, Middle, new Vector2(-116f, 0f), new Vector2(54f, 54f), film, Color.white);
            var watchGroup = watch.gameObject.AddComponent<CanvasGroup>();
            Button close = TextButton(panel, new Vector2(185f, -234f), new Vector2(330f, 82f), "No Thanks", 38f, MenuButton, out _);

            var quick = canvas.gameObject.AddComponent<QuickUpgrade>();
            Set(quick, "harbor", Object.FindFirstObjectByType<Harbor>(FindObjectsInactive.Include));
            Set(quick, "aquarium", aquarium);
            Set(quick, "player", player);
            Set(quick, "hud", hud);
            Set(quick, "ad", Object.FindFirstObjectByType<RewardedAd>(FindObjectsInactive.Include));
            Set(quick, "finale", Object.FindFirstObjectByType<FinaleShow>(FindObjectsInactive.Include));
            Set(quick, "journal", journal);
            Set(quick, "orders", Object.FindFirstObjectByType<FishOrders>(FindObjectsInactive.Include));
            Set(quick, "shop", Object.FindFirstObjectByType<DiveShop>(FindObjectsInactive.Include));
            Set(quick, "openButton", openButton);
            Set(quick, "openIcon", icon);
            Set(quick, "panel", panel.gameObject);
            Set(quick, "nameText", name);
            Set(quick, "worthText", worth);
            Set(quick, "infoText", info);
            Set(quick, "watchButton", watch);
            Set(quick, "watchGroup", watchGroup);
            Set(quick, "closeButton", close);
            panel.gameObject.SetActive(false);
            return quick;
        }
    }
}

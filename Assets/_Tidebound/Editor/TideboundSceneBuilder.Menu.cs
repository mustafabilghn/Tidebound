using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>Ayarlar menüsü (bkz. SettingsMenu) ve final kutlaması (bkz. FinaleShow).</summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Color MenuBack = new Color(0.05f, 0.11f, 0.19f, 0.97f);
        private static readonly Color MenuButton = new Color(0.20f, 0.40f, 0.60f);
        private static readonly Color MenuGo = new Color(0.24f, 0.62f, 0.32f);
        private static readonly Color MenuQuit = new Color(0.62f, 0.30f, 0.28f);

        private static Canvas OverlayCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rect = HarborUi.Rect(name, parent, Middle, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Button TextButton(Transform parent, Vector2 position, Vector2 size, string text, float font, Color color,
            out TextMeshProUGUI label)
        {
            Image back = ui.Image("Dugme_" + text, parent, Middle, position, size, ui.Panel, color);
            back.raycastTarget = true;
            label = ui.Text("Yazi", back.transform, Middle, Vector2.zero, size - new Vector2(16f, 8f), text, font, Color.white);
            HarborUi.Fit(label, 18f);
            return ButtonOn(back);
        }

        private Slider MenuSlider(Transform parent, Vector2 position, float smallest, float largest)
        {
            var size = new Vector2(260f, 34f);
            RectTransform root = HarborUi.Rect("Kaydirici", parent, Middle, position, size);
            var slider = root.gameObject.AddComponent<Slider>();
            Image track = ui.Image("Yol", root, Middle, Vector2.zero, new Vector2(size.x, 14f), ui.Panel, new Color(1f, 1f, 1f, 0.18f));
            track.raycastTarget = true;
            RectTransform fillArea = HarborUi.Rect("DolumAlani", root, Middle, Vector2.zero, new Vector2(size.x, 14f));
            Image fill = ui.Image("Dolum", fillArea, Middle, Vector2.zero, Vector2.zero, ui.Panel, HarborHud.GoldColor);
            RectTransform handleArea = HarborUi.Rect("TutamakAlani", root, Middle, Vector2.zero, size);
            Image handle = ui.Image("Tutamak", handleArea, Middle, Vector2.zero, new Vector2(34f, 0f), ui.Disc, Color.white);
            handle.raycastTarget = true;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.minValue = smallest;
            slider.maxValue = largest;
            slider.value = 1f;
            return slider;
        }

        private void BuildSettings()
        {
            // ---- Sol üstteki dişli: günlük düğmesinin altında; açık günlük onu da örter.
            Transform screen = hud.transform;
            Sprite gear = HarborAssets.Icon("ui_gear", 96, q =>
            {
                float r = q.magnitude;
                float tooth = Mathf.Cos(Mathf.Atan2(q.y, q.x) * 8f) > 0.1f ? 0.94f : 0.70f;
                return new Color(1f, 1f, 1f, r < tooth && r > 0.30f ? 1f : 0f);
            });
            Image open = ui.Image("AyarDugmesi", screen, new Vector2(0f, 1f), new Vector2(28f, -244f), new Vector2(92f, 92f), ui.Panel,
                HarborUi.Ink);
            open.raycastTarget = true;
            ui.Image("Disli", open.transform, Middle, new Vector2(0f, 6f), new Vector2(54f, 54f), gear, Color.white);
            TextMeshProUGUI openKey = ui.Text("Tus", open.transform, Middle, new Vector2(0f, -30f), new Vector2(80f, 28f), "Esc", 22f,
                new Color(1f, 1f, 1f, 0.8f));
            open.transform.SetSiblingIndex(screen.Find("GunlukDugmesi").GetSiblingIndex() + 1);
            Button gearButton = ButtonOn(open);

            // ---- Menü
            Canvas canvas = OverlayCanvas("AyarMenusu", 600);
            RectTransform panel = Stretch("Panel", canvas.transform);
            Image dim = ui.Image("Karartma", panel, Middle, Vector2.zero, Vector2.zero, ui.Panel, new Color(0.01f, 0.04f, 0.08f, 0.66f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;
            Image cover = ui.Image("Kapak", panel, Middle, Vector2.zero, new Vector2(1340f, 880f), ui.Panel, MenuBack);
            cover.raycastTarget = true;
            ui.Text("Baslik", panel, Middle, new Vector2(0f, 372f), new Vector2(800f, 80f), "Game Paused", 58f, Color.white);
            ui.Image("Cizgi", panel, Middle, new Vector2(0f, 322f), new Vector2(1220f, 4f), ui.Panel, new Color(1f, 1f, 1f, 0.16f));
            ui.Image("Ayrac", panel, Middle, new Vector2(40f, 0f), new Vector2(4f, 590f), ui.Panel, new Color(1f, 1f, 1f, 0.12f));

            void Section(string text, float x, float y) => ui.Text("Bolum_" + text, panel, Middle, new Vector2(x, y), new Vector2(520f, 46f),
                text, 30f, HarborHud.GoldColor, TextAlignmentOptions.Left);

            void Name(string text, float y) => ui.Text("Ad_" + text, panel, Middle, new Vector2(-480f, y), new Vector2(240f, 46f), text,
                32f, Color.white, TextAlignmentOptions.Left);

            (Slider, TextMeshProUGUI) SliderRow(string text, float y, float smallest, float largest)
            {
                Name(text, y);
                Slider slider = MenuSlider(panel, new Vector2(-205f, y), smallest, largest);
                TextMeshProUGUI value = ui.Text("Deger_" + text, panel, Middle, new Vector2(6f, y), new Vector2(100f, 46f), "100%", 28f,
                    HarborHud.FishColor, TextAlignmentOptions.Left);
                return (slider, value);
            }

            (Button, TextMeshProUGUI) SwitchRow(string text, float y)
            {
                Name(text, y);
                Button button = TextButton(panel, new Vector2(-270f, y), new Vector2(130f, 52f), "On", 30f, MenuButton,
                    out TextMeshProUGUI value);
                return (button, value);
            }

            Section("SOUND", -340f, 272f);
            var (master, masterText) = SliderRow("Volume", 214f, 0f, 1f);
            var (effects, effectsText) = SliderRow("Effects", 154f, 0f, 1f);
            var (ambience, ambienceText) = SliderRow("Ambience", 94f, 0f, 1f);
            Section("SCREEN", -340f, 24f);
            var (fullscreen, fullscreenText) = SwitchRow("Fullscreen", -34f);
            var (shadows, shadowsText) = SwitchRow("Shadows", -98f);
            Section("DIVING CAMERA", -340f, -168f);
            var (look, lookText) = SliderRow("Mouse speed", -226f, GameSettings.SlowestLook, GameSettings.FastestLook);
            var (invert, invertText) = SwitchRow("Invert up/down", -288f);

            // ---- Tuşlar
            Section("CONTROLS", 360f, 272f);
            // Dalış ve denizaltı satırları sondadır: açılana kadar gizlenince arada boşluk kalmaz.
            string[,] keys =
            {
                { "WASD / Arrows", "Move" },
                { "E", "Use and buy" },
                { "J", "Fish journal" },
                { "R", "Free upgrade (ad)" },
                { "Esc / P", "This menu" },
                { "Hold E", "Come up from a dive" },
                { "Mouse", "Look around under water" },
                { "Left click", "Fire the harpoon" },
                { "Space / Shift", "Swim up and down" },
                { "F", "Submarine headlight" }
            };
            var diveRows = new System.Collections.Generic.List<GameObject>();
            var subRows = new System.Collections.Generic.List<GameObject>();
            // Adlar tek tek karşılaştırılır: "up/down" içindeki eğik çizgi Transform.Find için alt nesne demektir.
            foreach (Transform child in panel)
                if (child.name is "Bolum_DIVING CAMERA" or "Ad_Mouse speed" or "Deger_Mouse speed" or "Ad_Invert up/down")
                    diveRows.Add(child.gameObject);
            diveRows.Add(look.gameObject);
            diveRows.Add(invert.gameObject);
            TextMeshProUGUI menuKey = null;
            // Reklamlar kapalı sürümde R tuşu yoktur.
            bool ads = HarborAssets.Config().adsEnabled;
            int row = 0;
            for (int i = 0; i < keys.GetLength(0); i++)
            {
                if (!ads && keys[i, 0] == "R") continue;
                float y = 214f - row++ * 56f;
                Image cap = ui.Image("Kapak_" + i, panel, Middle, new Vector2(182f, y), new Vector2(214f, 46f), ui.Panel,
                    new Color(0.96f, 0.97f, 1f));
                TextMeshProUGUI key = ui.Text("Tus", cap.transform, Middle, Vector2.zero, new Vector2(198f, 40f), keys[i, 0], 28f,
                    new Color(0.08f, 0.15f, 0.25f));
                HarborUi.Fit(key, 18f);
                TextMeshProUGUI what = ui.Text("Is_" + i, panel, Middle, new Vector2(476f, y), new Vector2(344f, 46f), keys[i, 1], 28f,
                    Color.white, TextAlignmentOptions.Left);
                HarborUi.Fit(what, 18f);

                if (keys[i, 0] == "Esc / P") menuKey = key;
                List(keys[i, 0])?.AddRange(new[] { cap.gameObject, what.gameObject });
            }

            System.Collections.Generic.List<GameObject> List(string key) =>
                key == "F" ? subRows : key == "Hold E" || key == "Mouse" || key == "Left click" || key == "Space / Shift" ? diveRows : null;

            Button resume = TextButton(panel, new Vector2(-190f, -376f), new Vector2(320f, 78f), "Resume", 40f, MenuGo, out _);
            Button quit = TextButton(panel, new Vector2(190f, -376f), new Vector2(320f, 78f), "Quit Game", 40f, MenuQuit, out _);

            var menu = canvas.gameObject.AddComponent<SettingsMenu>();
            Set(menu, "panel", panel.gameObject);
            Set(menu, "gearButton", gearButton);
            Set(menu, "resumeButton", resume);
            Set(menu, "quitButton", quit);
            Set(menu, "masterSlider", master);
            Set(menu, "masterText", masterText);
            Set(menu, "effectsSlider", effects);
            Set(menu, "effectsText", effectsText);
            Set(menu, "ambienceSlider", ambience);
            Set(menu, "ambienceText", ambienceText);
            Set(menu, "lookSlider", look);
            Set(menu, "lookText", lookText);
            Set(menu, "invertButton", invert);
            Set(menu, "invertText", invertText);
            Set(menu, "fullscreenButton", fullscreen);
            Set(menu, "fullscreenText", fullscreenText);
            Set(menu, "shadowsButton", shadows);
            Set(menu, "shadowsText", shadowsText);
            Set(menu, "journal", journal);
            Set(menu, "orders", Object.FindFirstObjectByType<FishOrders>(FindObjectsInactive.Include));
            Set(menu, "shop", Object.FindFirstObjectByType<DiveShop>(FindObjectsInactive.Include));
            Set(menu, "sun", sunLight);
            Set(menu, "aquarium", Object.FindFirstObjectByType<Aquarium>(FindObjectsInactive.Include));
            Set(menu, "diveRows", diveRows.ToArray());
            Set(menu, "subRows", subRows.ToArray());
            Set(menu, "openKeyText", openKey);
            Set(menu, "menuKeyText", menuKey);
            panel.gameObject.SetActive(false);
        }

        /// <summary>Yeni beliren satın alma noktasını kamerayla gösteren parça (bkz. PadSpotlight).</summary>
        private void BuildSpotlight(Aquarium aquarium, HarborPlayer player)
        {
            var spotlight = Empty("YeniNoktaGosterimi", world).AddComponent<PadSpotlight>();
            Set(spotlight, "harbor", harbor);
            Set(spotlight, "player", player);
            Set(spotlight, "cameraRig", cameraRig);
            Set(spotlight, "hud", hud);
            Set(spotlight, "aquarium", aquarium);
            Set(spotlight, "shop", Object.FindFirstObjectByType<DiveShop>(FindObjectsInactive.Include));
        }

        private void BuildFinale(Aquarium aquarium, HarborPlayer player)
        {
            // ---- Havai fişekler: akvaryumun arkasında yükselir.
            var show = new GameObject("Final");
            var burst = new GameObject("HavaiFisek", typeof(MeshFilter), typeof(MeshRenderer));
            burst.transform.SetParent(show.transform, false);
            var renderer = burst.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = glowHalo;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var fireworks = burst.AddComponent<Fireworks>();
            Set(fireworks, "sounds", sounds);
            Set(fireworks, "center", new Vector3(HallOrigin.x, 0f, HallOrigin.y + 24f));
            Set(fireworks, "half", new Vector2(36f, 22f));
            Set(fireworks, "height", new Vector2(15f, 29f));

            // ---- Arayüz: üst alt siyah şerit, atlama ipucu ve kutlama kartı.
            Canvas canvas = OverlayCanvas("FinalArayuzu", 550);
            canvas.transform.SetParent(show.transform, false);
            RectTransform overlay = Stretch("Ortu", canvas.transform);
            Sprite solid = HarborAssets.Icon("ui_solid", 8, q => Color.white);
            foreach (float side in new[] { 0f, 1f })
            {
                Image bar = ui.Image("Serit", overlay, new Vector2(0.5f, side), Vector2.zero, new Vector2(0f, 84f), solid, Color.black);
                bar.rectTransform.anchorMin = new Vector2(0f, side);
                bar.rectTransform.anchorMax = new Vector2(1f, side);
                bar.rectTransform.sizeDelta = new Vector2(0f, 84f);
            }

            TextMeshProUGUI skip = ui.Text("Atla", overlay, new Vector2(1f, 0f), new Vector2(-40f, 18f), new Vector2(320f, 46f),
                "Space  skip", 30f, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.Right);

            Image card = ui.Image("Kart", overlay, Middle, new Vector2(0f, -110f), new Vector2(820f, 520f), ui.Panel,
                new Color(0.05f, 0.11f, 0.19f, 0.90f));
            var group = card.gameObject.AddComponent<CanvasGroup>();
            ui.Text("Baslik", card.transform, Middle, new Vector2(0f, 180f), new Vector2(760f, 100f), "Congratulations!", 82f,
                HarborHud.GoldColor, TextAlignmentOptions.Center, true);
            ui.Text("AltBaslik", card.transform, Middle, new Vector2(0f, 98f), new Vector2(760f, 56f), "Your aquarium is complete", 42f,
                Color.white);
            ui.Image("Cizgi", card.transform, Middle, new Vector2(0f, 56f), new Vector2(560f, 4f), ui.Panel, new Color(1f, 1f, 1f, 0.2f));
            TextMeshProUGUI stats = ui.Text("Ozet", card.transform, Middle, new Vector2(0f, -40f), new Vector2(700f, 160f), "", 34f,
                HarborHud.FishColor);
            stats.lineSpacing = 18f;
            Button keep = TextButton(card.transform, new Vector2(0f, -184f), new Vector2(360f, 82f), "Keep Playing", 40f, MenuGo, out _);

            var finale = show.AddComponent<FinaleShow>();
            Set(finale, "aquarium", aquarium);
            Set(finale, "journal", journal);
            Set(finale, "player", player);
            Set(finale, "rig", cameraRig);
            Set(finale, "view", camera);
            Set(finale, "cycle", cycle);
            Set(finale, "sounds", sounds);
            Set(finale, "fireworks", fireworks);
            Set(finale, "hud", hud.GetComponent<Canvas>());
            Set(finale, "overlay", overlay.gameObject);
            Set(finale, "card", group);
            Set(finale, "statsText", stats);
            Set(finale, "continueButton", keep);
            Set(finale, "skipHint", skip.gameObject);

            // ---- Kamera turu: fener, adanÄ±n saÄŸÄ±, kapÄ±dan bÃ¼tÃ¼n yapÄ±, sol kanat, dev tank, saÄŸ kanat, geniÅŸ kapanÄ±ÅŸ.
            // BakÄ±ÅŸlar yÃ¼ksekte tutulur ki Ã¼stte gÃ¶kyÃ¼zÃ¼ ve havai fiÅŸekler gÃ¶rÃ¼nsÃ¼n.
            Set(finale, "eyes", new[]
            {
                new Vector3(68f, 20f, 34f), new Vector3(48f, 24f, 30f), new Vector3(15f, 24f, 18f), new Vector3(-18f, 18f, 40f),
                new Vector3(0f, 14f, 58f), new Vector3(36f, 19f, 48f), new Vector3(14.5f, 30f, 2f)
            });
            Set(finale, "looks", new[]
            {
                new Vector3(44f, 9f, 72f), new Vector3(30f, 8f, 72f), new Vector3(14.5f, 8f, 70f), new Vector3(-2f, 7f, 70f),
                new Vector3(16f, 8f, 90f), new Vector3(20f, 7f, 76f), new Vector3(14.5f, 11f, 76f)
            });
            Set(finale, "times", new[] { 0f, 7f, 14f, 21f, 28f, 35f, 42f });
            overlay.gameObject.SetActive(false);
        }
    }
}

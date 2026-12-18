using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Görev panosu: akvaryumun girişindeki ahşap panonun üstündeki canlı yazılar, önündeki "E" halkası ve ekranda açılan
    /// görev penceresi. Panonun ahşabı <see cref="AquariumArt"/> ile çizilir.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Color PinRed = new Color(0.86f, 0.22f, 0.20f);
        private static readonly Color StampRed = new Color(0.80f, 0.18f, 0.16f, 0.94f);

        private void BuildOrders(Aquarium aquarium, HarborPlayer player, DiveZone dive, SubZone deep)
        {
            Vector3 local = grandArt.OrderBoardAt;
            Vector3 board = HallAt(local.x, local.y, local.z);
            Vector3 front = board + new Vector3(0f, AquariumArt.OrderSink * AquariumArt.OrderScale, -1.55f);

            Transform root = Empty("SiparisPanosu", world, board).transform;
            var orders = root.gameObject.AddComponent<FishOrders>();
            Transform ring = FloorRing(root, front, 0.85f, p.Marker, "OrderRing");
            RectTransform prompt = KeyPrompt("SiparisGosterge", root, front + new Vector3(-1.7f, 0.7f, 0f), out RectTransform cap);

            // ---- Panonun üstündeki yazılar: dünyada sabit durur, kameraya dönmez.
            var go = new GameObject("PanoYazilari", typeof(RectTransform));
            var face = (RectTransform)go.transform;
            face.SetParent(root, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            face.sizeDelta = new Vector2(400f, 340f);
            face.localScale = Vector3.one * (0.01f * AquariumArt.OrderScale);
            face.position = board + new Vector3(0f, 2.22f, -0.17f) * AquariumArt.OrderScale;

            HarborUi.Fit(ui.Text("Baslik", face, Middle, new Vector2(0f, 151f), new Vector2(262f, 40f), "DIVE MISSIONS", 31f, PaperColor), 18f);
            Image boardArea = ui.Image("Bolge", face, Middle, new Vector2(0f, 111f), new Vector2(220f, 34f), ui.Panel, new Color(0.08f, 0.50f, 0.55f));
            boardArea.pixelsPerUnitMultiplier = 2f;
            TextMeshProUGUI boardAreaText = ui.Text("Yazi", boardArea.transform, Middle, Vector2.zero, new Vector2(212f, 32f), "DIVE PIER", 22f, Color.white);
            HarborUi.Fit(boardAreaText, 14f);
            var boardNotes = new FishOrders.Note[FishOrders.Slots];
            for (int i = 0; i < boardNotes.Length; i++) boardNotes[i] = BoardNote(face, i);
            RectTransform boardReward = HarborUi.Rect("Odul", face, Middle, new Vector2(0f, -70f), new Vector2(220f, 36f));
            TextMeshProUGUI boardName = ui.Text("Ad", boardReward, Middle, new Vector2(-61f, 0f), new Vector2(90f, 34f), "REWARD", 19f, InkBrown);
            HarborUi.Fit(boardName, 12f);
            ui.Image("Altin", boardReward, Middle, new Vector2(5f, 0f), new Vector2(26f, 26f), ui.Coin, Color.white);
            TextMeshProUGUI boardGold = ui.Text("Tutar", boardReward, Middle, new Vector2(63f, 0f), new Vector2(82f, 36f), "10K", 31f, InkBrown);
            HarborUi.Fit(boardGold, 18f);
            // Kilit yazısı tek bir geniş kâğıtta: üç görev kâğıdını örter.
            RectTransform boardEmpty = HarborUi.Rect("Bos", face, Middle, new Vector2(0f, 24f), new Vector2(356f, 160f));
            ui.Image("Kenar", boardEmpty, Middle, Vector2.zero, new Vector2(356f, 160f), ui.Panel, CoverEdge);
            ui.Image("Kagit", boardEmpty, Middle, Vector2.zero, new Vector2(342f, 146f), ui.Panel, PaperColor);
            ui.Text("Yazi", boardEmpty, Middle, Vector2.zero, new Vector2(330f, 130f),
                "Catch all dive fish\nto unlock missions", 30f, InkBrown);

            // ---- Ekrandaki pencere.
            RectTransform panel = HarborUi.Rect("Siparisler", hud.transform, Middle, Vector2.zero, Vector2.zero);
            Stretch(panel);
            Image dim = ui.Image("Karartma", panel, Middle, Vector2.zero, Vector2.zero, ui.Panel, new Color(0.02f, 0.06f, 0.1f, 0.62f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            Button closeZone = ButtonOn(dim);

            Image frame = ui.Image("Cerceve", panel, Middle, new Vector2(0f, -20f), new Vector2(1240f, 720f), ui.Panel, CoverEdge);
            frame.raycastTarget = true;
            ui.Image("Tahta", panel, Middle, new Vector2(0f, -20f), new Vector2(1212f, 692f), ui.Panel, new Color(0.55f, 0.36f, 0.20f));
            ui.Image("Mantar", panel, Middle, new Vector2(0f, -20f), new Vector2(1168f, 648f), ui.Panel, new Color(0.80f, 0.60f, 0.37f));
            ui.Image("BaslikKenar", panel, Middle, new Vector2(0f, 340f), new Vector2(560f, 104f), ui.Panel, CoverEdge);
            ui.Image("BaslikTahta", panel, Middle, new Vector2(0f, 340f), new Vector2(536f, 82f), ui.Panel, CoverLeather);
            ui.Text("Baslik", panel, Middle, new Vector2(0f, 340f), new Vector2(520f, 80f), "DIVE MISSIONS", 52f, PaperColor);

            Image screenArea = ui.Image("Bolge", panel, Middle, new Vector2(0f, 265f), new Vector2(520f, 42f), ui.Panel, new Color(0.08f, 0.50f, 0.55f));
            screenArea.pixelsPerUnitMultiplier = 2f;
            TextMeshProUGUI screenAreaText = ui.Text("Yazi", screenArea.transform, Middle, Vector2.zero, new Vector2(500f, 40f), "DIVE FROM THE PIER", 30f, Color.white);
            HarborUi.Fit(screenAreaText, 18f);
            var screenNotes = new FishOrders.Card[FishOrders.Slots];
            for (int i = 0; i < screenNotes.Length; i++) screenNotes[i] = ScreenNote(panel, i);

            RectTransform screenReward = HarborUi.Rect("Odul", panel, Middle, new Vector2(0f, -222f), new Vector2(560f, 76f));
            ui.Image("Kagit", screenReward, Middle, Vector2.zero, new Vector2(560f, 76f), ui.Panel, PaperColor);
            ui.Text("Ad", screenReward, Middle, new Vector2(-130f, 0f), new Vector2(220f, 70f), "REWARD", 42f, InkBrown);
            ui.Image("Altin", screenReward, Middle, new Vector2(18f, 0f), new Vector2(52f, 52f), ui.Coin, Color.white);
            TextMeshProUGUI screenGold = ui.Text("Tutar", screenReward, Middle, new Vector2(148f, 0f), new Vector2(190f, 70f), "10K", 52f, InkBrown);
            HarborUi.Fit(screenGold, 30f);

            Image action = ui.Image("Dugme", panel, Middle, new Vector2(0f, -312f), new Vector2(540f, 80f), ui.Panel, new Color(0.42f, 0.34f, 0.70f));
            action.raycastTarget = true;
            Button actionButton = ButtonOn(action);
            TextMeshProUGUI actionText = ui.Text("Yazi", action.transform, Middle, Vector2.zero, new Vector2(520f, 70f), "WATCH AD TO CLAIM", 38f, Color.white);
            HarborUi.Fit(actionText, 24f);

            TextMeshProUGUI panelEmpty = ui.Text("Bos", panel, Middle, new Vector2(0f, -20f), new Vector2(1000f, 240f),
                "Catch all dive fish\nto unlock missions", 44f, InkBrown);

            Image cross = ui.Image("Kapat", panel, Middle, new Vector2(596f, 316f), new Vector2(76f, 76f), ui.Disc, PinRed);
            cross.raycastTarget = true;
            Button close = ButtonOn(cross);
            ui.Text("Carpi", cross.transform, Middle, Vector2.zero, new Vector2(70f, 70f), "X", 40f, Color.white);
            panel.gameObject.SetActive(false);

            Set(orders, "harbor", harbor);
            Set(orders, "journal", journal);
            Set(orders, "aquarium", aquarium);
            Set(orders, "player", player);
            Set(orders, "sounds", sounds);
            Set(orders, "effects", effects);
            Set(orders, "hud", hud);
            Set(orders, "spot", Marker(world, "SiparisNoktasi", front));
            Set(orders, "ring", ring);
            Set(orders, "target", Marker(world, "Hedef_Siparis", board + new Vector3(0f, 6.4f, -0.6f)));
            Set(orders, "prompt", prompt.gameObject);
            Set(orders, "keyCap", cap);
            Set(orders, "worldRoot", face.gameObject);
            Set(orders, "worldRewardRow", boardReward.gameObject);
            Set(orders, "worldReward", boardGold);
            Set(orders, "worldEmpty", boardEmpty.gameObject);
            Set(orders, "worldAreaBack", boardArea);
            Set(orders, "worldArea", boardAreaText);
            Set(orders, "panelAreaBack", screenArea);
            Set(orders, "panelArea", screenAreaText);
            Set(orders, "panelRewardRow", screenReward.gameObject);
            Set(orders, "panelReward", screenGold);
            Set(orders, "actionButton", actionButton);
            Set(orders, "actionBack", action);
            Set(orders, "actionText", actionText);
            Set(orders, "panel", panel.gameObject);
            Set(orders, "panelEmpty", panelEmpty.gameObject);
            Set(orders, "closeButton", close);
            Set(orders, "closeZone", closeZone);
            Set(orders, "icons", speciesIcons);
            Set(orders, "ad", BuildRewardedAd());
            orders.ConfigureNotes(boardNotes, screenNotes);
            UnityEditor.EditorUtility.SetDirty(orders);

            Set(aquarium, "orders", orders);
            Set(dive, "orders", orders);
            Set(deep, "orders", orders);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // Dünyadaki panoda bir kâğıdın yazıları: balık resmi, adet ve damga. 100 birim = 1 m.
        private FishOrders.Note BoardNote(Transform parent, int index)
        {
            RectTransform root = HarborUi.Rect("Kagit" + index, parent, Middle, new Vector2((index - 1) * 120f, 24f), new Vector2(104f, 130f));
            root.localRotation = Quaternion.Euler(0f, 0f, AquariumArt.OrderNoteTilt[index]);
            var note = new FishOrders.Note { root = root.gameObject };
            note.icon = ui.Image("Balik", root, Middle, new Vector2(0f, 22f), new Vector2(92f, 66f), speciesIcons[0], Color.white);
            note.icon.preserveAspect = true;
            note.count = ui.Text("Adet", root, Middle, new Vector2(0f, -28f), new Vector2(96f, 40f), "0/1", 36f, InkBrown);
            note.stamp = Stamp(root, new Vector2(0f, 46f), new Vector2(86f, 24f), 18f);
            return note;
        }

        // Penceredeki bir sipariş kâğıdı: raptiye, balığın resmi, adı ve adedi.
        private FishOrders.Card ScreenNote(Transform parent, int index)
        {
            RectTransform root = HarborUi.Rect("Siparis" + index, parent, Middle, new Vector2((index - 1) * 372f, 26f), new Vector2(336f, 420f));
            root.localRotation = Quaternion.Euler(0f, 0f, AquariumArt.OrderNoteTilt[index] * 0.5f);
            ui.Image("Golge", root, Middle, new Vector2(9f, -10f), new Vector2(336f, 420f), ui.Panel, new Color(0.2f, 0.1f, 0.02f, 0.35f));
            ui.Image("Kagit", root, Middle, Vector2.zero, new Vector2(336f, 420f), ui.Panel, PaperColor);
            ui.Image("Raptiye", root, Middle, new Vector2(0f, 190f), new Vector2(38f, 38f), ui.Disc, index == 1 ? new Color(0.14f, 0.55f, 0.55f) : PinRed);

            var note = new FishOrders.Card { root = root.gameObject };
            note.icon = ui.Image("Balik", root, Middle, new Vector2(0f, 62f), new Vector2(240f, 160f), speciesIcons[0], Color.white);
            note.icon.preserveAspect = true;
            note.label = ui.Text("Ad", root, Middle, new Vector2(0f, -58f), new Vector2(304f, 48f), "Barracuda", 36f, InkBrown);
            HarborUi.Fit(note.label, 22f);
            note.count = ui.Text("Adet", root, Middle, new Vector2(0f, -135f), new Vector2(304f, 90f), "0/1", 72f, InkBrown);
            note.stamp = Stamp(root, new Vector2(72f, 148f), new Vector2(170f, 54f), 32f);
            return note;
        }

        private GameObject Stamp(Transform parent, Vector2 position, Vector2 size, float fontSize)
        {
            Image stamp = ui.Image("Damga", parent, Middle, position, size, ui.Panel, StampRed);
            stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            ui.Text("Yazi", stamp.transform, Middle, Vector2.zero, size, "DONE!", fontSize, Color.white);
            stamp.gameObject.SetActive(false);
            return stamp.gameObject;
        }
    }
}

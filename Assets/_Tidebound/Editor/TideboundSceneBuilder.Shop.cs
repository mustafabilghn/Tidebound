using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>Dalış dükkânı (bkz. DiveShop): girişin sağındaki tezgâhta tabela yazısı, "E" halkası ve yükseltme menüsü.</summary>
    public sealed partial class TideboundSceneBuilder
    {
        private DiveShop BuildShop(Aquarium aquarium, HarborPlayer player, DiveZone dive, SubZone deep)
        {
            // Girişin sağındaki tezgâh (bkz. GrandAquariumArt); halka tezgâhın giriş yoluna bakan yanında.
            Vector3 local = grandArt.InfoDeskAt;
            Vector3 desk = HallAt(local.x, local.y, local.z);
            Vector3 front = desk + new Vector3(-2.1f, 0f, 0f);

            Transform root = Empty("DalisDukkani", world, desk).transform;
            var shop = root.gameObject.AddComponent<DiveShop>();
            // Akvaryum açılınca beliren işaretler: halka ve tuş.
            Transform signs = Empty("Isaretler", root).transform;
            Transform ring = FloorRing(signs, front, 0.85f, p.Marker, "ShopRing");
            RectTransform prompt = KeyPrompt("DukkanGosterge", signs, front + new Vector3(-1.5f, 0.7f, 0f), out RectTransform cap);

            // Rafın tabelasındaki yazı: dünyada sabit durur, kameraya dönmez.
            var nameplate = new GameObject("TabelaYazisi", typeof(RectTransform));
            var face = (RectTransform)nameplate.transform;
            face.SetParent(root, false);
            var sheet = nameplate.AddComponent<Canvas>();
            sheet.renderMode = RenderMode.WorldSpace;
            sheet.worldCamera = camera;
            nameplate.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            face.sizeDelta = new Vector2(300f, 56f);
            face.localScale = Vector3.one * 0.01f;
            face.position = desk + new Vector3(0f, 3.72f, 1.47f);
            HarborUi.Fit(ui.Text("Yazi", face, Middle, Vector2.zero, face.sizeDelta, "DIVE SHOP", 44f, new Color(0.08f, 0.17f, 0.30f)), 20f);

            Set(shop, "harbor", harbor);
            Set(shop, "journal", journal);
            Set(shop, "aquarium", aquarium);
            Set(shop, "player", player);
            Set(shop, "sounds", sounds);
            Set(shop, "effects", effects);
            Set(shop, "hud", hud);
            Set(shop, "signs", signs.gameObject);
            Set(shop, "nameplate", nameplate);
            Set(shop, "spot", Marker(world, "DukkanNoktasi", front));
            Set(shop, "ring", ring);
            Set(shop, "prompt", prompt.gameObject);
            Set(shop, "keyCap", cap);
            BuildShopMenu(shop, player, dive, deep);

            Set(dive, "shop", shop);
            Set(deep, "shop", shop);
            return shop;
        }

        private void BuildShopMenu(DiveShop shop, HarborPlayer player, DiveZone dive, SubZone deep)
        {
            Canvas canvas = OverlayCanvas("DukkanMenusu", 500);
            RectTransform panel = Stretch("Panel", canvas.transform);
            Image dim = ui.Image("Karartma", panel, Middle, Vector2.zero, Vector2.zero, ui.Panel, new Color(0.02f, 0.06f, 0.1f, 0.66f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            Button closeZone = ButtonOn(dim);

            var size = new Vector2(1560f, 900f);
            ShopBox("Golge", panel, new Vector2(0f, -14f), size, new Color(0f, 0f, 0f, 0.35f), 0.5f);
            Image cover = ShopBox("Kapak", panel, Vector2.zero, size, new Color(0.55f, 0.83f, 0.92f), 0.5f);
            cover.raycastTarget = true;
            ShopBox("Ic", panel, Vector2.zero, size - new Vector2(16f, 16f), new Color(0.05f, 0.11f, 0.19f), 0.5f);
            ui.Text("Baslik", panel, Middle, new Vector2(-455f, 388f), new Vector2(520f, 80f), "DIVE SHOP", 64f, Color.white);

            Button diverTab = TextButton(panel, new Vector2(60f, 386f), new Vector2(300f, 76f), "DIVER", 38f, MenuButton, out _);
            Button subTab = TextButton(panel, new Vector2(372f, 386f), new Vector2(300f, 76f), "SUBMARINE", 38f, MenuButton, out _);
            ui.Image("Altin", panel, Middle, new Vector2(578f, 386f), new Vector2(46f, 46f), ui.Coin, Color.white);
            TextMeshProUGUI gold = ui.Text("Tutar", panel, Middle, new Vector2(668f, 386f), new Vector2(124f, 60f), "0", 42f,
                HarborHud.GoldColor, TextAlignmentOptions.Left);
            HarborUi.Fit(gold, 22f);

            Image cross = ui.Image("Kapat", panel, Middle, new Vector2(742f, 426f), new Vector2(78f, 78f), ui.Disc, PinRed);
            cross.raycastTarget = true;
            Button close = ButtonOn(cross);
            ui.Text("Carpi", cross.transform, Middle, Vector2.zero, new Vector2(70f, 70f), "X", 42f, Color.white);

            BuildShopPortrait(shop, panel, player, dive, deep);

            var rows = new DiveShop.Row[DiveShop.PerTab];
            Sprite[] icons = DiveShopArt.Icons();
            Sprite check = DiveShopArt.Check();
            for (int i = 0; i < rows.Length; i++) rows[i] = ShopRow(panel, i, icons[i], check);

            TextMeshProUGUI locked = ui.Text("Kilit", panel, Middle, new Vector2(0f, -49f), new Vector2(880f, 160f),
                "Unlock the submarine area\nfirst", 44f, Color.white);
            panel.gameObject.SetActive(false);

            Set(shop, "panel", panel.gameObject);
            Set(shop, "diverTab", diverTab);
            Set(shop, "diverBack", diverTab.GetComponent<Image>());
            Set(shop, "subTab", subTab);
            Set(shop, "subBack", subTab.GetComponent<Image>());
            Set(shop, "lockText", locked);
            Set(shop, "goldText", gold);
            Set(shop, "closeButton", close);
            Set(shop, "closeZone", closeZone);
            Set(shop, "icons", icons);
            shop.ConfigureRows(rows);
            UnityEditor.EditorUtility.SetDirty(shop);
        }

        // Soldaki su penceresi: dalgıç ya da denizaltı, altında sekmenin toplam seviyesi.
        private void BuildShopPortrait(DiveShop shop, Transform panel, HarborPlayer player, DiveZone dive, SubZone deep)
        {
            Image window = ShopBox("Pencere", panel, new Vector2(-455f, -48f), new Vector2(560f, 744f), Color.white, 0.7f);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Transform inside = window.transform;
            ui.Image("Su", inside, Middle, Vector2.zero, new Vector2(560f, 744f), DiveShopArt.Water(), Color.white);
            for (int b = 0; b < 14; b++)
            {
                float side = 10f + b * 7 % 22;
                ui.Image("Kabarcik" + b, inside, Middle, new Vector2(-240f + b * 137 % 490, -225f + b * 223 % 575), new Vector2(side, side),
                    ui.Disc, new Color(1f, 1f, 1f, 0.14f));
            }

            ui.Image("Golge", inside, Middle, new Vector2(0f, -190f), new Vector2(420f, 70f), ui.Disc, new Color(0f, 0.04f, 0.1f, 0.30f));
            Sprite diver = DiveShopArt.DiverPortrait(player, dive), submarine = DiveShopArt.SubPortrait(deep);
            Image portrait = ui.Image("Resim", inside, Middle, new Vector2(0f, 74f), new Vector2(590f, 590f), diver, Color.white);

            ShopBox("Seviye", inside, new Vector2(0f, -302f), new Vector2(500f, 100f), new Color(0.02f, 0.07f, 0.13f, 0.82f), 1f);
            TextMeshProUGUI title = ui.Text("SeviyeAdi", inside, Middle, new Vector2(-80f, -282f), new Vector2(300f, 44f), "Diver level", 30f,
                HarborHud.FishColor, TextAlignmentOptions.Left);
            TextMeshProUGUI level = ui.Text("SeviyeSayi", inside, Middle, new Vector2(160f, -282f), new Vector2(140f, 44f), "0 / 12", 32f,
                HarborHud.GoldColor, TextAlignmentOptions.Right);
            Image track = ShopBox("Cubuk", inside, new Vector2(0f, -326f), new Vector2(460f, 18f), new Color(1f, 1f, 1f, 0.16f), 3f);
            var left = new Vector2(0f, 0.5f);
            Image fill = ui.Image("Dolu", track.transform, left, Vector2.zero, new Vector2(120f, 18f), ui.Panel, HarborHud.GoldColor);
            fill.pixelsPerUnitMultiplier = 3f;

            Set(shop, "portrait", portrait);
            Set(shop, "diverPortrait", diver);
            Set(shop, "subPortrait", submarine);
            Set(shop, "levelTitle", title);
            Set(shop, "levelText", level);
            Set(shop, "levelFill", fill.rectTransform);
        }

        // Yuvarlak köşeli kutu; sharp büyüdükçe köşe keskinleşir.
        private Image ShopBox(string name, Transform parent, Vector2 position, Vector2 size, Color color, float sharp)
        {
            Image box = ui.Image(name, parent, Middle, position, size, ui.Panel, color);
            box.pixelsPerUnitMultiplier = sharp;
            return box;
        }

        private DiveShop.Row ShopRow(Transform parent, int index, Sprite symbol, Sprite check)
        {
            var area = new Vector2(900f, 170f);
            RectTransform root = HarborUi.Rect("Satir" + index, parent, Middle, new Vector2(298f, 236f - index * 190f), area);
            ShopBox("Zemin", root, Vector2.zero, area, new Color(0.10f, 0.20f, 0.33f), 0.8f);
            var row = new DiveShop.Row { root = root.gameObject, pips = new Image[DiveShop.Levels] };

            row.iconBack = ShopBox("SimgeZemin", root, new Vector2(-366f, 0f), new Vector2(136f, 136f), Color.white, 0.8f);
            row.icon = ui.Image("Simge", root, Middle, new Vector2(-366f, 0f), new Vector2(100f, 100f), symbol, Color.white);
            row.name = ui.Text("Ad", root, Middle, new Vector2(-43f, 44f), new Vector2(470f, 56f), "Harpoon Power", 44f, Color.white,
                TextAlignmentOptions.Left);
            HarborUi.Fit(row.name, 24f);
            row.effect = ui.Text("Etki", root, Middle, new Vector2(-43f, -4f), new Vector2(470f, 40f), "", 30f, HarborHud.FishColor,
                TextAlignmentOptions.Left);
            HarborUi.Fit(row.effect, 18f);
            for (int pip = 0; pip < row.pips.Length; pip++)
                row.pips[pip] = ShopBox("Seviye" + pip, root, new Vector2(-224f + pip * 112f, -50f), new Vector2(102f, 20f), Color.white, 3f);

            var button = new Vector2(230f, 100f);
            ShopBox("DugmeGolge", root, new Vector2(312f, -6f), button, new Color(0f, 0f, 0f, 0.28f), 1f);
            row.button = TextButton(root, new Vector2(312f, 0f), button, "25K", 46f, MenuGo, out TextMeshProUGUI price);
            row.back = row.button.GetComponent<Image>();
            row.price = price;
            price.rectTransform.anchoredPosition = new Vector2(25f, 0f);
            price.rectTransform.sizeDelta = new Vector2(144f, 80f);
            row.coin = ui.Image("Altin", row.button.transform, Middle, new Vector2(-69f, 0f), new Vector2(50f, 50f), ui.Coin, Color.white)
                .gameObject;
            row.check = ui.Image("Tamam", row.button.transform, Middle, new Vector2(-62f, 0f), new Vector2(50f, 50f), check,
                HarborHud.GoldColor).gameObject;
            return row;
        }
    }
}

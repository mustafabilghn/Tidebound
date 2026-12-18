using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Balık günlüğü: HUD'daki kitap düğmesi ve tam ekran kitap. Sayfa başına bir balık ailesi; sayfada 4 kart, açık denizde 10 (iki sıra).
    /// Düzen 1920x1080 referans tuvalinde merkezden ölçülür (x sağa, y yukarı).
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Color CoverEdge = new Color(0.27f, 0.15f, 0.07f);
        private static readonly Color CoverLeather = new Color(0.47f, 0.28f, 0.14f);
        private static readonly Color PaperColor = new Color(0.97f, 0.92f, 0.79f);
        private static readonly Color Spine = new Color(0.78f, 0.66f, 0.46f);
        private static readonly Color InkBrown = new Color(0.29f, 0.20f, 0.13f);
        private static readonly Color SoftBrown = new Color(0.54f, 0.42f, 0.27f);
        private static readonly Color BadgeRed = new Color(0.90f, 0.20f, 0.20f);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        private HarborJournal journal;
        private Sprite[] speciesIcons;

        private void BuildJournal()
        {
            Transform canvas = hud.transform;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            // Fare tıklamaları için bir kez gerekir; oyunun başka yerinde fare girdisi yok.
            var eventSystem = new GameObject("OlayDizgesi", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(null);

            Sprite[] icons = JournalArt.SpeciesIcons(out Sprite[] silhouettes);
            speciesIcons = icons;
            Sprite hex = JournalArt.Hex();
            Sprite pill = JournalArt.Pill();
            Sprite check = JournalArt.Check();
            Sprite bookIcon = JournalArt.BookIcon();

            journal = canvas.gameObject.AddComponent<HarborJournal>();

            // ---- HUD düğmesi
            Image open = ui.Image("GunlukDugmesi", canvas, new Vector2(0f, 1f), new Vector2(28f, -136f), new Vector2(92f, 92f), ui.Panel,
                HarborUi.Ink);
            open.raycastTarget = true;
            Button openButton = ButtonOn(open);
            ui.Image("Simge", open.transform, Middle, new Vector2(0f, 4f), new Vector2(66f, 66f), bookIcon, Color.white);
            ui.Text("Tus", open.transform, Middle, new Vector2(28f, -30f), new Vector2(34f, 30f), "J", 24f, new Color(1f, 1f, 1f, 0.8f));
            GameObject openBadge = Badge(open.transform, new Vector2(34f, 34f), hex);

            // ---- Kitap
            RectTransform book = HarborUi.Rect("Gunluk", canvas, Middle, Vector2.zero, Vector2.zero);
            book.anchorMin = Vector2.zero;
            book.anchorMax = Vector2.one;
            book.offsetMin = Vector2.zero;
            book.offsetMax = Vector2.zero;
            book.pivot = Middle;

            Image dim = ui.Image("Karartma", book, Middle, Vector2.zero, Vector2.zero, ui.Panel, new Color(0.02f, 0.06f, 0.1f, 0.62f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;
            Button closeZone = ButtonOn(dim);

            // Sekmeler kapağın altında kalır; yalnızca dışa taşan kısımları görünür.
            var tabs = new JournalTab[FishSpecies.Pages];
            for (int i = 0; i < tabs.Length; i++) tabs[i] = BuildTab(book, i, icons[FishSpecies.PageStart(i)], hex);

            Image cover = ui.Image("Kapak", book, Middle, Vector2.zero, new Vector2(1660f, 900f), ui.Panel, CoverEdge);
            cover.raycastTarget = true;
            ui.Image("KapakIc", book, Middle, Vector2.zero, new Vector2(1636f, 876f), ui.Panel, CoverLeather);
            ui.Image("Sayfa", book, Middle, Vector2.zero, new Vector2(1564f, 800f), ui.Panel, PaperColor);

            TextMeshProUGUI title = ui.Text("Baslik", book, Middle, new Vector2(0f, 340f), new Vector2(1000f, 84f), "Sardine Family", 60f,
                InkBrown);
            HarborUi.Fit(title, 34f);
            TextMeshProUGUI subtitle = ui.Text("AltBaslik", book, Middle, new Vector2(0f, 282f), new Vector2(1000f, 60f),
                "Found at the Pier", 36f, SoftBrown);
            HarborUi.Fit(subtitle, 26f);
            ui.Image("Cizgi", book, Middle, new Vector2(0f, 240f), new Vector2(1300f, 5f), ui.Panel, new Color(0.80f, 0.68f, 0.47f));

            // Kartlar en kalabalık sayfaya göre yapılır; günlük her sayfada kullanılmayanları gizleyip kalanları dizer.
            var cards = new JournalCard[FishSpecies.MaxPerPage];
            for (int i = 0; i < cards.Length; i++)
            {
                HarborJournal.CardLayout(i, FishSpecies.PageSize(0), out Vector2 cardAt, out float cardScale);
                cards[i] = BuildCard(book, cardAt, icons[0], pill, check);
                cards[i].transform.localScale = Vector3.one * cardScale;
                cards[i].gameObject.SetActive(i < FishSpecies.PageSize(0));
            }

            TextMeshProUGUI count = ui.Text("Sayac", book, Middle, new Vector2(0f, -352f), new Vector2(640f, 50f), "Discovered  0 / 4", 30f,
                SoftBrown);
            TextMeshProUGUI pageNumber = ui.Text("SayfaNo", book, Middle, new Vector2(560f, -352f), new Vector2(200f, 50f), "1 / 5", 30f,
                SoftBrown);

            Button previous = FoldCorner(book, "Onceki", new Vector2(-724f, -352f), "<");
            Button next = FoldCorner(book, "Sonraki", new Vector2(724f, -352f), ">");

            ui.Text("Ipucu", book, Middle, new Vector2(0f, -496f), new Vector2(900f, 50f), "A / D  page", 32f,
                Color.white, TextAlignmentOptions.Center, true);

            Set(journal, "harbor", harbor);
            Set(journal, "sounds", sounds);
            Set(journal, "effects", effects);
            Set(journal, "bookRoot", book.gameObject);
            Set(journal, "titleText", title);
            Set(journal, "subtitleText", subtitle);
            Set(journal, "countText", count);
            Set(journal, "pageText", pageNumber);
            Set(journal, "cards", cards);
            Set(journal, "tabs", tabs);
            Set(journal, "previousButton", previous);
            Set(journal, "nextButton", next);
            Set(journal, "closeZone", closeZone);
            Set(journal, "icons", icons);
            Set(journal, "silhouettes", silhouettes);
            Set(journal, "openButton", openButton);
            Set(journal, "openRect", open.rectTransform);
            Set(journal, "openBadge", openBadge);
        }

        private static Button ButtonOn(Image graphic)
        {
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.None;
            var navigation = new Navigation { mode = Navigation.Mode.None };
            button.navigation = navigation;
            return button;
        }

        private GameObject Badge(Transform parent, Vector2 position, Sprite hex)
        {
            Image badge = ui.Image("Rozet", parent, Middle, position, new Vector2(40f, 44f), hex, BadgeRed);
            ui.Text("Unlem", badge.transform, Middle, new Vector2(0f, 1f), new Vector2(40f, 40f), "!", 30f, Color.white);
            return badge.gameObject;
        }

        private JournalTab BuildTab(Transform parent, int index, Sprite icon, Sprite hex)
        {
            Image back = ui.Image("Sekme" + index, parent, Middle, new Vector2(866f, 316f - 90f * index), new Vector2(76f, 72f), ui.Panel,
                new Color(0.62f, 0.45f, 0.28f));
            back.raycastTarget = true;
            Button button = ButtonOn(back);
            Image face = ui.Image("Simge", back.transform, Middle, new Vector2(-4f, 0f), new Vector2(50f, 50f), icon, Color.white);
            face.preserveAspect = true;
            GameObject mystery = ui.Text("Soru", back.transform, Middle, new Vector2(-4f, 0f), new Vector2(50f, 56f), "?", 44f,
                Color.white).gameObject;
            mystery.SetActive(false);
            GameObject badge = Badge(back.transform, new Vector2(26f, 30f), hex);
            badge.transform.localScale = Vector3.one * 0.8f;

            var tab = back.gameObject.AddComponent<JournalTab>();
            Set(tab, "background", back);
            Set(tab, "icon", face);
            Set(tab, "mystery", mystery);
            Set(tab, "badge", badge);
            Set(tab, "rect", back.rectTransform);
            Set(tab, "button", button);
            return tab;
        }

        private Button FoldCorner(Transform parent, string name, Vector2 position, string arrow)
        {
            Image zone = ui.Image(name, parent, Middle, position, new Vector2(130f, 90f), ui.Panel, new Color(1f, 1f, 1f, 0f));
            zone.raycastTarget = true;
            Button button = ButtonOn(zone);
            ui.Text("Ok", zone.transform, Middle, Vector2.zero, new Vector2(100f, 80f), arrow, 64f, SoftBrown);
            return button;
        }

        private JournalCard BuildCard(Transform parent, Vector2 center, Sprite sampleIcon, Sprite pill, Sprite check)
        {
            RectTransform root = HarborUi.Rect("Kart", parent, Middle, center, new Vector2(330f, 320f));
            Image glow = ui.Image("Parilti", root, Middle, Vector2.zero, new Vector2(372f, 362f), ui.Panel, new Color(1f, 0.85f, 0.3f, 0.5f));
            Image plate = ui.Image("Cerceve", root, Middle, Vector2.zero, new Vector2(330f, 320f), ui.Panel, new Color(0.78f, 0.62f, 0.40f));
            Image window = ui.Image("Pencere", root, Middle, Vector2.zero, new Vector2(290f, 280f), ui.Panel, new Color(0.30f, 0.66f, 0.80f));
            Image icon = ui.Image("Balik", root, Middle, Vector2.zero, new Vector2(250f, 250f), sampleIcon, Color.white);
            icon.preserveAspect = true;
            TextMeshProUGUI question = ui.Text("Soru", root, Middle, new Vector2(0f, 4f), new Vector2(200f, 160f), "?", 150f,
                new Color(0.62f, 0.84f, 0.94f, 0.9f));

            ui.Image("Kurdele", root, Middle, new Vector2(0f, -207f), new Vector2(330f, 56f), ui.Panel, new Color(0.93f, 0.83f, 0.60f));
            TextMeshProUGUI nameText = ui.Text("Ad", root, Middle, new Vector2(0f, -207f), new Vector2(304f, 50f), "Sardine", 36f, InkBrown);
            HarborUi.Fit(nameText, 22f);

            // Derin deniz türlerinde iki satır olur: ipucu ve ödül.
            TextMeshProUGUI unseen = ui.Text("Bulunmadi", root, Middle, new Vector2(0f, -283f), new Vector2(440f, 100f), "25 Gold", 38f,
                SoftBrown);
            HarborUi.Fit(unseen, 24f);

            RectTransform found = HarborUi.Rect("Bulundu", root, Middle, new Vector2(0f, -283f), new Vector2(260f, 76f));
            ui.Image("Kenar", found, Middle, Vector2.zero, new Vector2(266f, 82f), pill, new Color(0.62f, 0.38f, 0.05f));
            ui.Image("Dolgu", found, Middle, Vector2.zero, new Vector2(252f, 70f), pill, new Color(1f, 0.80f, 0.20f));
            TextMeshProUGUI foundText = ui.Text("Odul", found, Middle, new Vector2(0f, 1f), new Vector2(220f, 60f), "+25", 46f,
                new Color(0.31f, 0.17f, 0.03f));

            RectTransform done = HarborUi.Rect("Alindi", root, Middle, new Vector2(0f, -283f), new Vector2(300f, 56f));
            ui.Image("Onay", done, Middle, new Vector2(-104f, 0f), new Vector2(44f, 44f), check, Color.white);
            TextMeshProUGUI doneText = ui.Text("OnayYazi", done, Middle, new Vector2(26f, 0f), new Vector2(210f, 50f), "Collected", 28f,
                new Color(0.22f, 0.52f, 0.28f));

            Image hit = ui.Image("Dokunma", root, Middle, new Vector2(0f, -80f), new Vector2(330f, 482f), ui.Panel,
                new Color(1f, 1f, 1f, 0f));
            hit.raycastTarget = true;
            Button button = ButtonOn(hit);

            var card = root.gameObject.AddComponent<JournalCard>();
            Set(card, "glow", glow);
            Set(card, "plate", plate);
            Set(card, "window", window);
            Set(card, "icon", icon);
            Set(card, "question", question);
            Set(card, "nameText", nameText);
            Set(card, "unseenText", unseen);
            Set(card, "foundRoot", found.gameObject);
            Set(card, "foundPill", found);
            Set(card, "foundText", foundText);
            Set(card, "doneRoot", done.gameObject);
            Set(card, "doneText", doneText);
            Set(card, "button", button);
            return card;
        }
    }
}

using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Oyundaki bütün NPC'ler tek listede; kimse bir başkasına benzemesin diye burada yan yana durur.</summary>
    internal static class Townsfolk
    {
        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        private static readonly Color Fair = Rgb(255, 211, 178);
        private static readonly Color Light = Rgb(244, 189, 150);
        private static readonly Color Tan = Rgb(212, 150, 104);
        private static readonly Color Brown = Rgb(160, 103, 68);
        private static readonly Color Deep = Rgb(112, 72, 50);

        private static readonly Color Black = Rgb(36, 32, 34);
        private static readonly Color Chestnut = Rgb(104, 62, 36);
        private static readonly Color Blond = Rgb(238, 196, 92);
        private static readonly Color Ginger = Rgb(204, 98, 40);
        private static readonly Color Grey = Rgb(186, 184, 180);

        // ---------------------------------------------------------------- Çalışanlar

        public static readonly NpcLook Cashier = new NpcLook
        {
            Id = "Cashier", Woman = true, Skin = Light, Hair = Chestnut, Style = NpcHair.Bun, Outfit = NpcOutfit.Apron,
            Top = Rgb(38, 166, 154), Trim = Rgb(24, 110, 104), Accent = Rgb(250, 240, 214), Pants = Rgb(62, 66, 90),
            Shoes = Rgb(96, 58, 40), ShortSleeves = true, Height = 0.97f, Width = 0.95f
        };

        public static readonly NpcLook BassCashier = new NpcLook
        {
            Id = "BassCashier", Skin = Tan, Hair = Black, Style = NpcHair.SidePart, Beard = NpcBeard.Mustache,
            Outfit = NpcOutfit.Vest, Top = Rgb(56, 128, 76), Trim = Rgb(36, 90, 54), Accent = Rgb(220, 60, 50),
            Pants = Rgb(74, 58, 44), Shoes = Rgb(50, 34, 24), Height = 1.05f, Width = 1.04f
        };

        public static readonly NpcLook CrabCashier = new NpcLook
        {
            Id = "CrabCashier", Woman = true, Skin = Fair, Hair = Ginger, Style = NpcHair.Curly, Wear = NpcHat.Headband,
            Outfit = NpcOutfit.Stripes, Top = Rgb(232, 112, 44), Trim = Rgb(170, 70, 30), Accent = Rgb(40, 150, 140),
            Pants = Rgb(56, 92, 140), Shoes = Rgb(246, 240, 228), ShortSleeves = true, Shorts = true, Height = 0.94f
        };

        public static readonly NpcLook SquidCashier = new NpcLook
        {
            Id = "SquidCashier", Skin = Brown, Hair = Black, Style = NpcHair.Bald, Beard = NpcBeard.Full,
            Glasses = NpcGlasses.Round, Outfit = NpcOutfit.Shirt, Top = Rgb(196, 86, 148), Trim = Rgb(248, 224, 238),
            Accent = Rgb(120, 50, 96), Pants = Rgb(52, 52, 66), Shoes = Rgb(40, 30, 30), Height = 1.02f, Width = 1.14f
        };

        public static readonly NpcLook BillCashier = new NpcLook
        {
            Id = "BillCashier", Woman = true, Skin = Light, Hair = Grey, Style = NpcHair.Bob, Glasses = NpcGlasses.Round,
            Outfit = NpcOutfit.Vest, Top = Rgb(52, 62, 112), Trim = Rgb(34, 40, 78), Accent = Rgb(250, 200, 60),
            Pants = Rgb(40, 40, 52), Shoes = Rgb(34, 28, 30), Height = 0.93f
        };

        public static readonly NpcLook CrabHelper = new NpcLook
        {
            Id = "CrabHelper", Skin = Fair, Hair = Blond, Style = NpcHair.Short, Wear = NpcHat.Cap,
            Outfit = NpcOutfit.Overalls, Top = Rgb(58, 108, 170), Trim = Rgb(244, 190, 40), Accent = Rgb(220, 64, 48),
            Hat = Rgb(220, 64, 48), Pants = Rgb(58, 108, 170), Shoes = Rgb(100, 64, 40), ShortSleeves = true,
            Height = 0.95f, Width = 0.96f
        };

        public static readonly NpcLook Deckhand = new NpcLook
        {
            Id = "Deckhand", Skin = Deep, Hair = Black, Style = NpcHair.Short, Beard = NpcBeard.Goatee,
            Wear = NpcHat.Beanie, Outfit = NpcOutfit.Stripes, Top = Rgb(34, 54, 96), Trim = Rgb(22, 34, 66),
            Accent = Rgb(240, 120, 40), Hat = Rgb(190, 50, 44), Pants = Rgb(70, 74, 80), Shoes = Rgb(40, 44, 40),
            Height = 1.04f, Width = 1.08f
        };

        public static readonly NpcLook Chef = new NpcLook
        {
            Id = "Chef", Skin = Tan, Hair = Black, Style = NpcHair.Short, Beard = NpcBeard.Mustache,
            Outfit = NpcOutfit.Chef, Top = Rgb(244, 242, 236), Trim = Rgb(214, 210, 200), Accent = Rgb(214, 50, 44),
            Pants = Rgb(48, 52, 62), Shoes = Rgb(32, 30, 30), Height = 0.99f, Width = 1.18f
        };

        public static readonly NpcLook Waiter = new NpcLook
        {
            Id = "Waiter", Skin = Light, Hair = Chestnut, Style = NpcHair.Slick, Outfit = NpcOutfit.Waiter,
            Top = Rgb(36, 36, 44), Trim = Rgb(24, 24, 30), Accent = Rgb(204, 44, 52), Pants = Rgb(36, 36, 44),
            Shoes = Rgb(20, 20, 22), Height = 1.07f, Width = 0.93f
        };

        // ---------------------------------------------------------------- Restoran konukları (masa sırasıyla)

        public static readonly NpcLook[] Guests =
        {
            new NpcLook
            {
                Id = "Guest0", Woman = true, Skin = Fair, Hair = Blond, Style = NpcHair.Long, Wear = NpcHat.SunHat,
                Outfit = NpcOutfit.Dress, Top = Rgb(240, 110, 96), Trim = Rgb(252, 236, 214), Accent = Rgb(250, 244, 232),
                Hat = Rgb(236, 202, 120), Pants = Rgb(240, 110, 96), Shoes = Rgb(150, 86, 50), ShortSleeves = true,
                Height = 0.98f
            },
            new NpcLook
            {
                Id = "Guest1", Skin = Light, Hair = Grey, Style = NpcHair.Bald, Beard = NpcBeard.Full,
                Glasses = NpcGlasses.Round, Outfit = NpcOutfit.Shirt, Top = Rgb(66, 126, 196), Trim = Rgb(240, 240, 236),
                Accent = Rgb(40, 80, 130), Pants = Rgb(150, 128, 96), Shoes = Rgb(86, 56, 36), Height = 0.95f, Width = 1.1f
            },
            new NpcLook
            {
                Id = "Guest2", Woman = true, Skin = Deep, Hair = Black, Style = NpcHair.Afro, Outfit = NpcOutfit.Dress,
                Top = Rgb(248, 196, 48), Trim = Rgb(58, 138, 88), Accent = Rgb(58, 138, 88), Pants = Rgb(248, 196, 48),
                Shoes = Rgb(58, 138, 88), ShortSleeves = true, Height = 1.02f, Width = 0.97f
            },
            new NpcLook
            {
                Id = "Guest3", Skin = Fair, Hair = Ginger, Style = NpcHair.Spiky, Outfit = NpcOutfit.Stripes,
                Top = Rgb(78, 160, 82), Trim = Rgb(48, 108, 54), Accent = Rgb(250, 214, 70), Pants = Rgb(172, 148, 108),
                Shoes = Rgb(226, 72, 56), ShortSleeves = true, Shorts = true, Height = 0.9f, Width = 0.94f
            },
            new NpcLook
            {
                Id = "Guest4", Woman = true, Skin = Tan, Hair = Black, Style = NpcHair.Ponytail, Wear = NpcHat.Flower,
                Outfit = NpcOutfit.Shirt, Top = Rgb(142, 96, 190), Trim = Rgb(236, 224, 248), Accent = Rgb(250, 130, 160),
                Pants = Rgb(244, 238, 226), Shoes = Rgb(96, 62, 130), ShortSleeves = true, Height = 1f, Width = 0.96f
            },
            new NpcLook
            {
                Id = "Guest5", Skin = Brown, Hair = Black, Style = NpcHair.Curly, Beard = NpcBeard.Goatee,
                Glasses = NpcGlasses.Shades, Outfit = NpcOutfit.Shirt, Top = Rgb(244, 120, 66), Trim = Rgb(252, 238, 190),
                Accent = Rgb(30, 130, 140), Pants = Rgb(30, 130, 140), Shoes = Rgb(240, 232, 214), ShortSleeves = true,
                Shorts = true, Height = 1.06f
            }
        };

        // ---------------------------------------------------------------- VIP konuklar: varlıklı iş adamları

        public static readonly NpcLook[] Vips =
        {
            new NpcLook
            {
                Id = "VipTall", Skin = Light, Hair = Black, Style = NpcHair.Slick, Glasses = NpcGlasses.Shades,
                Outfit = NpcOutfit.Suit, Top = Rgb(32, 44, 84), Trim = Rgb(22, 30, 60), Accent = Rgb(196, 34, 46),
                Pants = Rgb(32, 44, 84), Shoes = Rgb(24, 18, 18), Height = 1.1f, Width = 1.02f
            },
            new NpcLook
            {
                Id = "VipStout", Skin = Tan, Hair = Grey, Style = NpcHair.Short, Beard = NpcBeard.Mustache,
                Wear = NpcHat.Fedora, Glasses = NpcGlasses.Round, Outfit = NpcOutfit.Suit, Top = Rgb(58, 58, 66),
                Trim = Rgb(40, 40, 48), Accent = Rgb(238, 176, 30), Hat = Rgb(48, 48, 56), Pants = Rgb(58, 58, 66),
                Shoes = Rgb(66, 36, 22), Height = 1f, Width = 1.22f
            }
        };
    }
}

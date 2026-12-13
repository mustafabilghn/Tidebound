namespace Tidebound
{
    /// <summary>
    /// Balık günlüğündeki türler. Her sayfa bir yerin balıklarıdır; çoğu sayfa 4 tür taşır, açık deniz 10. Sıra sayfa sırasıdır:
    /// ilk tür başlangıç balığı, kalanlar nadirdir (ufuk adasına kadar kilitli sayfalarda hepsi nadirdir).
    /// </summary>
    public enum SpeciesId
    {
        // Sayfa 0: İskele sığlıkları
        Sardine, SilverSardine, Pufferfish, Seahorse,
        // Sayfa 1: Levrek Koyu
        SeaBass, GoldenBass, Mackerel, SeaBream,
        // Sayfa 2: Kayalık kıyı (Yengeç Koyu)
        Crab, BlueCrab, Lobster, Starfish,
        // Sayfa 3: Gece suları (Kalamar Suları)
        Squid, GiantSquid, GlowJelly, Octopus,
        // Sayfa 4: Açık deniz (dalgıçla, güneş alan üst sular); 10 tür, fiyata göre artan sırada
        Barracuda, MahiMahi, Tuna, Moray, Swordfish, Lionfish, SeaTurtle, MoonJelly, Ray, Dolphin,
        // Sayfa 5-7: Derin deniz (denizaltıyla), üç derinlik katmanı; her sayfada ödüle göre artan sırada
        // Alacakaranlık
        Shark, Sunfish, Oarfish, Hammerhead, Coelacanth, SpermWhale,
        // Gece yarısı
        Anglerfish, Viperfish, Nautilus, GulperEel, VampireSquid, Barreleye, FrilledShark, GoblinShark,
        // Dip
        GiantIsopod, TripodFish, DumboOctopus, Blobfish, Chimaera, SpiderCrab
    }

    /// <summary>Tür ve sayfa adları ile kuralları; sahne kurulumu ve günlük aynı yerden okur.</summary>
    public static class FishSpecies
    {
        public const int Pages = 8;
        /// <summary>Denizaltıyla keşfedilen ilk sayfa; bu ve sonrakiler derin denizdir.</summary>
        public const int FirstDeepPage = 5;
        /// <summary>Bir sayfadaki en çok tür sayısı (günlükte bu kadar kart yapılır).</summary>
        public const int MaxPerPage = 10;
        /// <summary>İlk bu kadar sayfa keşfedilebilir; kalanlar ufuk adasıyla açılır.</summary>
        public const int OpenPages = 8;
        public const int Count = 46;

        // İlk dört sayfa 4 tür taşır; açık deniz 10, derin denizin katmanları 6, 8 ve 6.
        private static readonly int[] Sizes = { 4, 4, 4, 4, 10, 6, 8, 6 };
        private static readonly int[] Starts = { 0, 4, 8, 12, 16, 26, 32, 40 };

        private static readonly string[] Names =
        {
            "Sardine", "Silver Sardine", "Pufferfish", "Seahorse",
            "Sea Bass", "Golden Bass", "Mackerel", "Sea Bream",
            "Crab", "Blue Crab", "Lobster", "Starfish",
            "Squid", "Giant Squid", "Glow Jelly", "Octopus",
            "Barracuda", "Mahi-Mahi", "Tuna", "Moray Eel", "Swordfish", "Lionfish", "Sea Turtle", "Moon Jelly", "Manta Ray", "Dolphin",
            "Shark", "Sunfish", "Oarfish", "Hammerhead", "Coelacanth", "Sperm Whale",
            "Anglerfish", "Viperfish", "Nautilus", "Gulper Eel", "Vampire Squid", "Barreleye", "Frilled Shark", "Goblin Shark",
            "Giant Isopod", "Tripod Fish", "Dumbo Octopus", "Blobfish", "Chimaera", "Spider Crab"
        };

        // Derin deniz türlerinin günlükte, bulunana kadar görünen ipucu (yerleşimle uyumlu olmalı; FirstDeep'ten başlar).
        private static readonly string[] Hints =
        {
            "Roams open shallows", "Above the coral garden", "In the tall kelp", "Among stone needles", "Deep inside the cave", "Above the first drop",
            "A light in the dark", "By the giant anchor", "In the sunken ruins", "Near the lost plane", "In the glowing forest",
            "High above the arch", "Under the rock arch", "Circles the shipwreck",
            "By the whale bones", "On the far east plain", "Over the whale bones", "Down in the trench", "Among the crystals",
            "Near the hot vents"
        };

        private static readonly string[] Titles =
        {
            "Pier Shallows", "Sea Bass Cove", "Rocky Shore", "Night Waters", "Open Sea", "Twilight Zone", "Midnight Zone", "The Abyss"
        };

        private static readonly string[] Places =
        {
            "Found at the Pier", "Found at Sea Bass Cove", "Found at Crab Cove", "Found in Squid Waters",
            "Found by diving off the island", "By submarine, down to 50 m", "By submarine, down to 100 m", "By submarine, down to 185 m"
        };

        public static string NameOf(int slot) => Names[slot];
        /// <summary>Bulunmamış derin deniz türünün nerede aranacağı; diğer türlerde null.</summary>
        public static string HintOf(int slot) => slot >= Starts[FirstDeepPage] ? Hints[slot - Starts[FirstDeepPage]] : null;
        public static string TitleOfPage(int page) => Titles[page];
        public static string PlaceOfPage(int page) => Places[page];
        public static int PageSize(int page) => Sizes[page];
        public static int PageStart(int page) => Starts[page];

        public static int PageOf(int slot)
        {
            for (int page = Pages - 1; page > 0; page--)
                if (slot >= Starts[page]) return page;
            return 0;
        }

        /// <summary>Sayfanın ilk türü: ilk yakalamada kendiliğinden bulunur, ödülü yoktur.</summary>
        public static bool IsStarter(int slot) => PageOf(slot) < 4 && slot == Starts[PageOf(slot)];

        /// <summary>Bu türler rastgele çıkmaz; kendi özel olaylarıyla bulunur.</summary>
        public static bool FoundByEvent(int slot) => slot == (int)SpeciesId.GoldenBass || slot == (int)SpeciesId.GiantSquid;

        /// <summary>Ufuk adasından önce yalnızca ilk dört sayfa keşfedilebilir.</summary>
        public static bool PageOpen(int page) => page < OpenPages;

        /// <summary>Balık türünün günlük sayfası; günlükte yeri olmayanlar (yemek) için -1.</summary>
        public static int PageOf(FishKind kind)
        {
            switch (kind)
            {
                case FishKind.Sardine: return 0;
                case FishKind.Bass: return 1;
                case FishKind.Crab: return 2;
                case FishKind.Squid: return 3;
                default: return -1;
            }
        }
    }
}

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
        // Sayfa 5: Derin deniz (denizaltıyla, karanlık derinlik)
        Shark, Oarfish, Anglerfish, Sunfish
    }

    /// <summary>Tür ve sayfa adları ile kuralları; sahne kurulumu ve günlük aynı yerden okur.</summary>
    public static class FishSpecies
    {
        public const int Pages = 6;
        /// <summary>Bir sayfadaki en çok tür sayısı (günlükte bu kadar kart yapılır).</summary>
        public const int MaxPerPage = 10;
        /// <summary>İlk bu kadar sayfa keşfedilebilir; kalanlar ufuk adasıyla açılır.</summary>
        public const int OpenPages = 6;
        public const int Count = 30;

        // Çoğu sayfa 4 tür taşır; açık deniz sayfası 10.
        private static readonly int[] Sizes = { 4, 4, 4, 4, 10, 4 };
        private static readonly int[] Starts = { 0, 4, 8, 12, 16, 26 };

        private static readonly string[] Names =
        {
            "Sardine", "Silver Sardine", "Pufferfish", "Seahorse",
            "Sea Bass", "Golden Bass", "Mackerel", "Sea Bream",
            "Crab", "Blue Crab", "Lobster", "Starfish",
            "Squid", "Giant Squid", "Glow Jelly", "Octopus",
            "Barracuda", "Mahi-Mahi", "Tuna", "Moray Eel", "Swordfish", "Lionfish", "Sea Turtle", "Moon Jelly", "Manta Ray", "Dolphin",
            "Shark", "Oarfish", "Anglerfish", "Sunfish"
        };

        private static readonly string[] Titles =
        {
            "Pier Shallows", "Sea Bass Cove", "Rocky Shore", "Night Waters", "Open Sea", "Deep Sea"
        };

        private static readonly string[] Places =
        {
            "Found at the Pier", "Found at Sea Bass Cove", "Found at Crab Cove", "Found in Squid Waters",
            "Found by diving off the island", "Found by submarine in the deep"
        };

        public static string NameOf(int slot) => Names[slot];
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

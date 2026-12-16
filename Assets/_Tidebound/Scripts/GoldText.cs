namespace Tidebound
{
    /// <summary>
    /// Altın miktarının yazılışı: bine kadar olduğu gibi, sonrası tek ondalıkla "k" (1.5k, 2k, 12.3k),
    /// milyondan itibaren "M" (1M, 1.8M, 1.25M; sayaç donmuş görünmesin diye iki ondalığa kadar).
    /// Her zaman aşağı yuvarlanır; böylece yazan altın hiçbir zaman eldekinden fazla görünmez.
    /// </summary>
    public static class GoldText
    {
        public static string Short(int gold)
        {
            if (gold < 1000) return gold.ToString();
            if (gold >= 1000000)
            {
                int hundredths = gold / 10000;
                int cents = hundredths % 100;
                string tail = cents == 0 ? "" : cents % 10 == 0 ? "." + cents / 10 : cents < 10 ? ".0" + cents : "." + cents;
                return hundredths / 100 + tail + "M";
            }

            int tenths = gold / 100;
            int whole = tenths / 10;
            int part = tenths % 10;
            return part == 0 ? whole + "k" : whole + "." + part + "k";
        }
    }
}

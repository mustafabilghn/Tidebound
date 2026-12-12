namespace Tidebound
{
    /// <summary>
    /// Altın miktarının yazılışı: bine kadar olduğu gibi, sonrası tek ondalıkla "k" (1.5k, 2k, 12.3k).
    /// Her zaman aşağı yuvarlanır; böylece yazan altın hiçbir zaman eldekinden fazla görünmez.
    /// </summary>
    public static class GoldText
    {
        public static string Short(int gold)
        {
            if (gold < 1000) return gold.ToString();
            int tenths = gold / 100;
            int whole = tenths / 10;
            int part = tenths % 10;
            return part == 0 ? whole + "k" : whole + "." + part + "k";
        }
    }
}

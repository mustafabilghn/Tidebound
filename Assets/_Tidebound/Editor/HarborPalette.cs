using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Sahnenin renk paleti: turkuaz su, sıcak ahşap, renkli tekneler.</summary>
    internal sealed class HarborPalette
    {
        public readonly Material Sand = HarborAssets.Lit("Sand", new Color(0.93f, 0.81f, 0.56f));
        public readonly Material Grass = HarborAssets.Lit("Grass", new Color(0.45f, 0.70f, 0.30f));
        public readonly Material RockLight = HarborAssets.Lit("RockLight", new Color(0.62f, 0.57f, 0.52f));
        public readonly Material RockDark = HarborAssets.Lit("RockDark", new Color(0.38f, 0.38f, 0.42f));
        public readonly Material PlankA = HarborAssets.Lit("PlankA", new Color(0.74f, 0.50f, 0.28f));
        public readonly Material PlankB = HarborAssets.Lit("PlankB", new Color(0.66f, 0.43f, 0.23f));
        public readonly Material PlankC = HarborAssets.Lit("PlankC", new Color(0.80f, 0.58f, 0.34f));
        public readonly Material WoodDark = HarborAssets.Lit("WoodDark", new Color(0.40f, 0.25f, 0.15f));
        public readonly Material WoodOld = HarborAssets.Lit("WoodOld", new Color(0.34f, 0.31f, 0.27f));
        public readonly Material Rope = HarborAssets.Lit("Rope", new Color(0.86f, 0.74f, 0.50f));
        public readonly Material Cream = HarborAssets.Lit("Cream", new Color(0.96f, 0.89f, 0.72f));
        public readonly Material Coral = HarborAssets.Lit("Coral", new Color(0.88f, 0.34f, 0.27f));
        public readonly Material CoralDark = HarborAssets.Lit("CoralDark", new Color(0.70f, 0.24f, 0.22f));
        public readonly Material Teal = HarborAssets.Lit("Teal", new Color(0.08f, 0.55f, 0.57f));
        public readonly Material Navy = HarborAssets.Lit("Navy", new Color(0.10f, 0.22f, 0.37f));
        public readonly Material Orange = HarborAssets.Lit("Orange", new Color(0.97f, 0.55f, 0.14f));
        public readonly Material White = HarborAssets.Lit("White", new Color(0.95f, 0.95f, 0.91f));
        public readonly Material Red = HarborAssets.Lit("Red", new Color(0.87f, 0.20f, 0.18f));
        public readonly Material Yellow = HarborAssets.Lit("Yellow", new Color(0.99f, 0.79f, 0.20f));
        public readonly Material Blue = HarborAssets.Lit("Blue", new Color(0.23f, 0.50f, 0.86f));
        public readonly Material Green = HarborAssets.Lit("Green", new Color(0.28f, 0.66f, 0.38f));
        public readonly Material Pink = HarborAssets.Lit("Pink", new Color(0.95f, 0.46f, 0.55f));
        public readonly Material Skin = HarborAssets.Lit("Skin", new Color(0.95f, 0.72f, 0.55f));
        public readonly Material Straw = HarborAssets.Lit("Straw", new Color(0.94f, 0.80f, 0.40f));
        public readonly Material Metal = HarborAssets.Lit("Metal", new Color(0.48f, 0.54f, 0.60f), 0.35f);
        public readonly Material Net = HarborAssets.Lit("Net", new Color(0.90f, 0.86f, 0.68f));
        public readonly Material FishBody = HarborAssets.Lit("FishBody", new Color(0.55f, 0.76f, 0.92f), 0.4f);
        public readonly Material FishFin = HarborAssets.Lit("FishFin", new Color(0.98f, 0.58f, 0.26f));
        public readonly Material Glow = HarborAssets.Lit("Glow", new Color(1f, 0.85f, 0.45f), 0.1f, new Color(1.1f, 0.75f, 0.3f));
        public readonly Material Gold = HarborAssets.Unlit("Gold", new Color(1f, 0.82f, 0.2f));
        public readonly Material Foam = HarborAssets.Unlit("Foam", new Color(0.90f, 0.99f, 1f));
        // Tezgâhtaki buz ışıkla aydınlanır; ışıksız köpük gece bembeyaz parlardı.
        public readonly Material Ice = HarborAssets.Lit("Ice", new Color(0.84f, 0.95f, 1f), 0.3f, new Color(0.05f, 0.07f, 0.09f));
        public readonly Material Line = HarborAssets.Unlit("FishingLine", new Color(0.97f, 0.98f, 1f));
        public readonly Material Marker = HarborAssets.Unlit("SpotMarker", new Color(0.52f, 0.96f, 1f));
        public readonly Material Arrow = HarborAssets.Unlit("GuideArrow", new Color(1f, 0.86f, 0.12f));
        public readonly Material ArrowShade = HarborAssets.Unlit("GuideArrowShade", new Color(0.92f, 0.60f, 0.05f));
        public readonly Material PadIdle = HarborAssets.Lit("PadIdle", new Color(0.30f, 0.44f, 0.60f));
        public readonly Material PadReady = HarborAssets.Lit("PadReady", new Color(1f, 0.76f, 0.18f), 0.1f, new Color(0.45f, 0.3f, 0.02f));
        public readonly Material Levrek = HarborAssets.Lit("FishLevrek", new Color(0.42f, 0.68f, 0.42f), 0.4f);
        public readonly Material Nature = HarborAssets.Forest();
    }
}

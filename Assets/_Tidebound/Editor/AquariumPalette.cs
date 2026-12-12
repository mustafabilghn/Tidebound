using System.Collections.Generic;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Akvaryumun renkleri. Adlar önizleme taslaklarındakilerle aynıdır; ortak renkler limanın paletinden, yenileri
    /// "Aq" önekiyle ayrı malzeme olarak gelir.
    /// </summary>
    internal sealed class AquariumPalette
    {
        private readonly Dictionary<string, Material> map = new Dictionary<string, Material>();

        public Material this[string name] => map[name];

        public AquariumPalette(HarborPalette p)
        {
            map["Coral"] = p.Coral;
            map["CoralDark"] = p.CoralDark;
            map["Pink"] = p.Pink;
            map["Orange"] = p.Orange;
            map["Yellow"] = p.Yellow;
            map["Teal"] = p.Teal;
            map["Blue"] = p.Blue;
            map["Red"] = p.Red;
            map["Green"] = p.Green;
            map["Cream"] = p.Cream;
            map["Navy"] = p.Navy;
            map["Gold"] = p.Gold;
            map["Metal"] = p.Metal;
            map["Sand"] = p.Sand;
            map["RockLight"] = p.RockLight;
            map["RockDark"] = p.RockDark;
            map["PlankA"] = p.PlankA;
            map["PlankB"] = p.PlankB;
            map["PlankC"] = p.PlankC;
            map["WoodDark"] = p.WoodDark;
            map["FishBody"] = p.FishBody;
            map["FishFin"] = p.FishFin;
            map["FishLevrek"] = p.Levrek;
            map["Grass"] = p.Grass;
            map["White"] = p.White;
            map["Straw"] = p.Straw;
            map["Rope"] = p.Rope;

            map["Purple"] = HarborAssets.Lit("AqPurple", new Color(0.62f, 0.38f, 0.82f));
            map["Lilac"] = HarborAssets.Lit("AqLilac", new Color(0.78f, 0.58f, 0.92f));
            map["Kelp"] = HarborAssets.Lit("AqKelp", new Color(0.22f, 0.55f, 0.28f));
            map["KelpLight"] = HarborAssets.Lit("AqKelpLight", new Color(0.42f, 0.74f, 0.32f));
            map["Anemone"] = HarborAssets.Lit("AqAnemone", new Color(0.95f, 0.45f, 0.62f));
            map["Brass"] = HarborAssets.Lit("AqBrass", new Color(0.85f, 0.62f, 0.22f), 0.4f);
            map["Slate"] = HarborAssets.Lit("AqSlate", new Color(0.30f, 0.38f, 0.46f));
            map["Jelly"] = HarborAssets.Lit("AqJelly", new Color(0.65f, 0.95f, 1f), 0.1f, new Color(0.2f, 0.7f, 0.9f));
            map["Light"] = HarborAssets.Lit("AqLight", new Color(1f, 0.93f, 0.62f), 0.1f, new Color(1f, 0.85f, 0.4f));
            map["Teak"] = HarborAssets.Lit("AqTeak", new Color(0.45f, 0.30f, 0.18f));
            map["Shell"] = HarborAssets.Lit("AqShell", new Color(0.98f, 0.86f, 0.80f));
            // Güverte tahtaları: sıcak, açık turuncu-kahve tonlar; aralarındaki koyu dolgu çizgi gibi görünür.
            map["DeckA"] = HarborAssets.Lit("AqDeckA", new Color(0.82f, 0.56f, 0.32f));
            map["DeckB"] = HarborAssets.Lit("AqDeckB", new Color(0.76f, 0.50f, 0.28f));
            map["DeckC"] = HarborAssets.Lit("AqDeckC", new Color(0.87f, 0.62f, 0.37f));
            map["DeckD"] = HarborAssets.Lit("AqDeckD", new Color(0.71f, 0.46f, 0.26f));
            // Bank: orta kahve tahta oturak, mavi-gri çelik ayaklar.
            map["BenchWood"] = HarborAssets.Lit("AqBenchWood", new Color(0.60f, 0.40f, 0.24f));
            map["BenchWoodDark"] = HarborAssets.Lit("AqBenchWoodDark", new Color(0.46f, 0.30f, 0.18f));
            map["BenchMetal"] = HarborAssets.Lit("AqBenchMetal", new Color(0.42f, 0.53f, 0.66f));
            map["DeckGap"] = HarborAssets.Lit("AqDeckGap", new Color(0.30f, 0.18f, 0.10f));
            // Açık deniz yeni türleri: müren, yunus, ay denizanası.
            map["Moray"] = HarborAssets.Lit("AqMoray", new Color(0.66f, 0.58f, 0.26f));
            map["MorayDark"] = HarborAssets.Lit("AqMorayDark", new Color(0.44f, 0.38f, 0.17f));
            map["Dolphin"] = HarborAssets.Lit("AqDolphin", new Color(0.52f, 0.64f, 0.76f));
            map["MoonJelly"] = HarborAssets.Lit("AqMoonJelly", new Color(0.82f, 0.88f, 0.98f), 0.1f, new Color(0.35f, 0.45f, 0.65f));
            // Henüz sergilenmeyen türlerin koyu gölgesi.
            map["Silhouette"] = HarborAssets.Lit("AqSilhouette", new Color(0.10f, 0.19f, 0.30f), 0.05f);

            map["Water"] = HarborAssets.Clear("AqWater", new Color(0.20f, 0.62f, 0.85f, 0.30f));
            map["WaterDeep"] = HarborAssets.Clear("AqWaterDeep", new Color(0.05f, 0.20f, 0.45f, 0.45f));
            map["WaterNight"] = HarborAssets.Clear("AqWaterNight", new Color(0.08f, 0.14f, 0.40f, 0.42f));
            map["WaterWarm"] = HarborAssets.Clear("AqWaterWarm", new Color(0.30f, 0.75f, 0.78f, 0.28f));
            map["Glass"] = HarborAssets.Clear("AqGlass", new Color(0.80f, 0.95f, 1f, 0.12f), 0.9f);
            map["Bubble"] = HarborAssets.Clear("AqBubble", new Color(0.95f, 1f, 1f, 0.55f), 0.9f);
            // Çatı: oyuncu içeri girince ikisi birden silinir, bu yüzden ahşap da yarı saydam türdendir.
            map["RoofGlass"] = HarborAssets.Clear("AqRoofGlass", new Color(0.80f, 0.95f, 1f, 0.14f), 0.9f);
            map["RoofWood"] = HarborAssets.Clear("AqRoofWood", new Color(0.40f, 0.25f, 0.15f, 1f), 0.1f);
        }
    }
}

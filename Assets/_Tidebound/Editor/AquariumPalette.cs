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
        public void Add(string name, Material material) => map[name] = material;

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
            map["Cork"] = HarborAssets.Lit("AqCork", new Color(0.78f, 0.57f, 0.34f));
            map["Paper"] = HarborAssets.Lit("AqPaper", new Color(0.99f, 0.95f, 0.83f));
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

        /// <summary>
        /// Büyük akvaryumun renkleri; taslak görüntüsü ve sahne aynı listeyi kullanır. Malzemeler geçicidir
        /// (<paramref name="keep"/> onları izler); sahne kurulurken düz renkler tek palet dokusuna, saydamlar assete döner.
        /// </summary>
        public void Grand(System.Func<Material, Material> keep)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit"), unlit = Shader.Find("Universal Render Pipeline/Unlit");

            void Solid(string name, float r, float g, float b)
            {
                var m = keep(new Material(lit) { name = name, color = new Color(r, g, b) });
                m.SetFloat("_Smoothness", 0.1f);
                map[name] = m;
            }

            void Lamp(string name, float r, float g, float b)
            {
                map[name] = keep(new Material(unlit) { name = name, color = new Color(r, g, b) });
            }

            void Sheer(string name, float r, float g, float b, float alpha)
            {
                var m = keep(new Material(map["Glass"]));
                m.name = name;
                m.color = new Color(r, g, b, alpha);
                map[name] = m;
            }

            Solid("Stone", 0.9f, 0.85f, 0.75f);
            Solid("StoneLight", 0.9f, 0.87f, 0.79f);
            Solid("StoneDark", 0.74f, 0.68f, 0.6f);
            Solid("Face", 0.93f, 0.83f, 0.6f);
            Solid("Cap", 1f, 0.95f, 0.76f);
            Solid("Olive", 0.78f, 0.73f, 0.6f);
            Solid("Boulder", 0.62f, 0.59f, 0.53f);
            Solid("TurtleShell", 0.36f, 0.45f, 0.22f);
            Solid("TurtleShellDark", 0.28f, 0.36f, 0.18f);
            Solid("TurtlePlate", 0.5f, 0.53f, 0.27f);
            Solid("TurtleRim", 0.66f, 0.58f, 0.3f);
            Solid("TurtleSkin", 0.56f, 0.64f, 0.36f);
            Solid("BoulderDark", 0.5f, 0.48f, 0.45f);
            Solid("DeckA", 0.83f, 0.55f, 0.3f);
            Solid("DeckB", 0.85f, 0.57f, 0.32f);
            Solid("DeckC", 0.81f, 0.53f, 0.29f);
            Solid("DeckD", 0.84f, 0.56f, 0.31f);
            Solid("DeckGap", 0.62f, 0.39f, 0.21f);
            Solid("Path", 0.97f, 0.78f, 0.49f);
            Solid("Rimstone", 0.78f, 0.78f, 0.74f);
            Solid("TankBase", 0.66f, 0.64f, 0.58f);
            Solid("Gravel", 0.86f, 0.84f, 0.72f);
            Solid("Lid", 0.82f, 0.84f, 0.82f);
            Solid("LeafLight", 0.55f, 0.83f, 0.3f);
            Solid("CreamLight", 0.95f, 0.85f, 0.62f);
            Solid("TankBed", 0.93f, 0.86f, 0.63f);
            Solid("NightBed", 0.34f, 0.42f, 0.58f);
            Solid("PoolBed", 0.58f, 0.9f, 0.86f);
            Solid("PoolDeep", 0.2f, 0.64f, 0.76f);
            Solid("OceanBed", 0.93f, 0.91f, 0.78f);
            Solid("FountainBed", 0.72f, 0.86f, 0.88f);
            Solid("WreckPort", 0.95f, 0.82f, 0.48f);
            Solid("TunnelRib", 0.62f, 0.78f, 0.94f);
            Solid("Night", 0.13f, 0.27f, 0.45f);
            Solid("FarRock", 0.46f, 0.66f, 0.76f);
            Solid("FarWeed", 0.36f, 0.68f, 0.66f);
            Solid("WreckHull", 0.56f, 0.44f, 0.34f);
            Solid("WreckDark", 0.36f, 0.28f, 0.24f);
            Solid("Sail", 0.82f, 0.86f, 0.8f);
            Solid("Rim", 0.62f, 0.85f, 0.97f);
            Solid("RockBlue", 0.44f, 0.54f, 0.66f);
            Solid("BayBed", 0.46f, 0.62f, 0.77f);
            Solid("BayWalk", 0.72f, 0.82f, 0.88f);
            Solid("VaultRing", 0.4f, 0.57f, 0.76f);
            Lamp("Light", 1f, 0.86f, 0.46f);
            Lamp("GlowPort", 1f, 0.82f, 0.35f);
            Lamp("GlowCyan", 0.45f, 0.95f, 1f);
            Lamp("GlowViolet", 0.68f, 0.55f, 1f);
            Lamp("GlowTank", 0.18f, 0.62f, 1f);
            Lamp("Foamy", 0.95f, 1f, 1f);
            Sheer("TankWater", 0.1f, 0.62f, 1f, 0.24f);
            Sheer("NightWater", 0.22f, 0.48f, 0.9f, 0.34f);
            Sheer("OceanWater", 0.55f, 0.7f, 0.84f, 0.13f);
            Sheer("ClearWater", 0.18f, 0.6f, 0.96f, 0.48f);
            Sheer("LagoonWater", 0.1f, 0.78f, 0.86f, 0.56f);
            Sheer("PaleWater", 0.7f, 0.82f, 0.86f, 0.16f);
            Sheer("BayGlass", 0.45f, 0.66f, 0.9f, 0.26f);
            Sheer("BayWater", 0.3f, 0.56f, 0.86f, 0.3f);
            Sheer("VaultGlass", 0.74f, 0.9f, 1f, 0.27f);
            Sheer("VaultShine", 0.92f, 0.98f, 1f, 0.5f);
            Sheer("FountainWater", 0.3f, 0.66f, 0.92f, 0.44f);
            Sheer("PoolWater", 0.1f, 0.68f, 0.86f, 0.44f);
            Sheer("JellyWater", 0.3f, 0.34f, 1f, 0.36f);
            Sheer("Curtain", 0.85f, 0.97f, 1f, 0.34f);
            Sheer("Foam", 0.95f, 1f, 1f, 0.55f);
            Sheer("TunnelGlass", 0.55f, 0.85f, 1f, 0.22f);
            Sheer("Glass", 0.7f, 0.92f, 1f, 0.09f);
        }
    }
}

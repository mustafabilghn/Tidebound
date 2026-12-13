using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Vapurla ufuk adasına yolculuk: güvertede ve adanın iskelesinde E'ye basılan iki halka, geminin rotası ve
    /// oyuncunun gemideki yeri. Adanın yürünebilir alanı da burada ayarlanır.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Güverteden gemiye atlanan halka; tersane güvertesinin gemiye bakan kenarındadır.
        private static readonly Vector3 HomeBoardingRing = new Vector3(10.4f, DeckY, -9.6f);
        private static readonly Vector3 HomeLanding = new Vector3(12.4f, DeckY, -9.6f);
        // Adadaki küçük iskelenin ucu ve inilen yer.
        private static readonly Vector3 IslandBoardingRing = new Vector3(12.1f, DeckY, 29.45f + HorizonShift);
        private static readonly Vector3 IslandLanding = new Vector3(12.5f, DeckY, 30.4f + HorizonShift);

        // Gemi (orta nokta) rıhtımdan doğuya çıkar, doğu sularından kuzeye döner ve adanın iskelesine kuzeye bakarak yanaşır.
        private static readonly Vector3[] VoyageRoute =
        {
            new Vector3(11f, 0f, -12.4f), new Vector3(15.5f, 0f, -12.4f), new Vector3(22f, 0f, -11.2f),
            new Vector3(26.5f, 0f, -6.5f), new Vector3(27.4f, 0f, -0.4f), new Vector3(27f, 0f, 7f),
            new Vector3(25.9f, 0f, 14f), new Vector3(22.5f, 0f, 18.5f), new Vector3(17.5f, 0f, 19.2f),
            new Vector3(15.2f, 0f, 21.2f), new Vector3(15f, 0f, 26f),
            // Ada kuzeye taşındı: gemi aynı yönde düz ilerleyip adanın iskelesine yanaşır (son nokta eskisinin HorizonShift kadar ilerisi).
            new Vector3(15f, 0f, 26f + HorizonShift)
        };

        private ShipVoyage BuildVoyage(SteamerBuild steamer, HarborPlayer player, CustomerBoatDirector lane)
        {
            Transform root = steamer.transform;
            Transform seat = Empty("Yolcu", root.Find("Govde"), new Vector3(-0.6f, 0.98f, 3f)).transform;
            ParticleSystem wake = Wake(root, new Vector3(0f, 0.08f, -3.7f), 2.6f);

            Transform voyageRoot = Empty("Yolculuk", world).transform;
            Vector3[] ringPositions = { HomeBoardingRing, IslandBoardingRing };
            Vector3[] landings = { HomeLanding, IslandLanding };
            string[] names = { "Ev", "Ada" };
            var rings = new Transform[2];
            var markers = new Transform[2];
            var drops = new Transform[2];
            var prompts = new GameObject[2];
            var caps = new RectTransform[2];

            for (int i = 0; i < 2; i++)
            {
                rings[i] = Empty("Halka" + names[i], voyageRoot, ringPositions[i]).transform;
                markers[i] = FloorRing(voyageRoot, ringPositions[i], 0.95f, p.Marker, "VoyageRing" + names[i]);
                drops[i] = Empty("Inis" + names[i], voyageRoot, landings[i]).transform;

                RectTransform prompt = ui.WorldPanel("GemiGosterge" + names[i], voyageRoot, ringPositions[i] + new Vector3(0f, 2.2f, 0f),
                    new Vector2(120f, 120f), 0.95f, camera);
                ui.Image("Zemin", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, prompt.sizeDelta, ui.Disc, HarborUi.Ink);
                Image cap = ui.Image("Tus", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f), ui.Panel,
                    new Color(0.96f, 0.97f, 1f));
                ui.Text("Harf", cap.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f), "E", 50f,
                    new Color(0.08f, 0.15f, 0.25f));
                prompt.gameObject.SetActive(false);
                prompts[i] = prompt.gameObject;
                caps[i] = cap.rectTransform;
            }

            // Ev halkası vapur bitene kadar görünmez; Play modunda ShipVoyage açar.
            markers[0].gameObject.SetActive(false);

            var voyage = root.gameObject.AddComponent<ShipVoyage>();
            Set(voyage, "harbor", harbor);
            Set(voyage, "player", player);
            Set(voyage, "cameraRig", cameraRig);
            Set(voyage, "sounds", sounds);
            Set(voyage, "effects", effects);
            Set(voyage, "steamer", steamer);
            Set(voyage, "lane", lane);
            Set(voyage, "seat", seat);
            Set(voyage, "wake", wake);
            Set(voyage, "route", VoyageRoute);
            Set(voyage, "rings", rings);
            Set(voyage, "markers", markers);
            Set(voyage, "drops", drops);
            Set(voyage, "prompts", prompts);
            Set(voyage, "keyCaps", caps);
            Set(voyage, "arrow", Marker(voyageRoot, "Hedef_Gemi", HomeBoardingRing + Vector3.up * 3.4f));
            return voyage;
        }

        // Ufuk adasında yalnız küçük iskele dikdörtgen bir alandır; adanın kendisi üst yüzeyinin çokgenidir.
        private static readonly WalkArea.Zone[] HorizonZones =
        {
            new WalkArea.Zone(11.0f, 28.85f + HorizonShift, 13.2f, 33.9f + HorizonShift), // vapurun küçük iskelesi
            new WalkArea.Zone(DivePierX - 1f, 28.9f + HorizonShift, DivePierX + 1f, 35.0f + HorizonShift) // dalış iskelesi
        };

        private void BuildHorizonWalking()
        {
            // Fener (tabanı 0,95 yarıçaplı).
            Block(HorizonLighthouse.x, HorizonLighthouse.y, 1.0f * LighthouseScale);

            // Adanın üst yüzeyi: MeshKit.Island ile aynı köşeler.
            Set(walkArea, "hillOutline", HorizonOutline());
            Set(walkArea, "hillCenter", HorizonCenter);
            Set(walkArea, "hillRise", 0.5f);
            BuildAquariumWalking();
        }
    }
}

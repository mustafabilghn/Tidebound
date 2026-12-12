using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Tersanenin ağlı vinci: yürüyüş yolunun doğusunda, suya dikili bir dikme; kolu doğudaki boş suya uzanır,
    /// ağ dolunca kuzeybatıya dönüp halkada duran balıkçının sepetine boşaltır.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Vector3 CranePost = new Vector3(7.2f, DeckY, -7f);
        private static readonly Vector3 CraneSpot = new Vector3(6.28f, DeckY, -5f);
        private const float CraneHeight = 4.8f;
        private const float CraneRestYaw = 8f;

        private NetCrane BuildNetCrane(Transform parent, HarborPlayer player, FishStack basket)
        {
            var root = Empty("Vinc", parent);
            Vector3 toSpot = CraneSpot - CranePost;
            toSpot.y = 0f;
            float reach = toSpot.magnitude;
            float dumpYaw = -Mathf.Atan2(toSpot.z, toSpot.x) * Mathf.Rad2Deg;

            var post = new MeshKit();
            post.Cylinder(p.WoodDark, new Vector3(CranePost.x, -1.3f, CranePost.z), 0.2f, DeckY + 1.3f, 8, p.PlankC);
            post.Box(p.PlankB, CranePost + new Vector3(0f, 0.08f, 0f), new Vector3(0.64f, 0.18f, 0.64f));
            post.Beam(p.WoodDark, CranePost, CranePost + Vector3.up * (CraneHeight + 0.2f), 0.24f);
            post.Cylinder(p.Rope, CranePost + new Vector3(0f, 1.15f, 0f), 0.19f, 0.34f, 10, p.Metal);
            // Çıkrığın dikmesi: balıkçı E'ye bastıkça çark döner.
            var wheelAt = new Vector3(6.76f, DeckY + 0.9f, CraneSpot.z);
            post.Beam(p.WoodDark, new Vector3(6.86f, DeckY, wheelAt.z), new Vector3(6.86f, wheelAt.y + 0.04f, wheelAt.z), 0.13f);
            Part("Dikme", root.transform, post, default, true, "CranePost");
            Block(6.86f, CraneSpot.z, 0.1f);

            var spokes = new MeshKit();
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f;
                float b = (i + 1) * Mathf.PI / 5f;
                var from = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * 0.33f;
                spokes.Beam(p.PlankB, from, new Vector3(0f, Mathf.Sin(b), Mathf.Cos(b)) * 0.33f, 0.08f);
                if (i % 2 == 0) spokes.Beam(p.PlankC, Vector3.zero, from * 1.3f, 0.05f);
            }

            spokes.Box(p.Metal, Vector3.zero, new Vector3(0.18f, 0.12f, 0.12f));
            Transform wheel = Part("Cark", root.transform, spokes, wheelAt, true, "CraneWheel").transform;

            Transform arm = Empty("Kol", root.transform, CranePost + Vector3.up * CraneHeight).transform;
            var boom = new MeshKit();
            var end = new Vector3(reach, 0.15f, 0f);
            boom.Beam(p.PlankB, new Vector3(-0.65f, 0f, 0f), end, 0.17f);
            boom.Beam(p.WoodDark, new Vector3(0f, -1.5f, 0f), new Vector3(reach * 0.5f, 0.05f, 0f), 0.1f);
            boom.Box(p.Metal, new Vector3(-0.65f, -0.12f, 0f), new Vector3(0.38f, 0.34f, 0.38f));
            boom.Ball(p.Metal, end, Vector3.one * 0.12f);
            Part("KolGovdesi", arm, boom, default, true, "CraneArm");
            Transform tip = Empty("Uc", arm, end).transform;
            arm.localRotation = Quaternion.Euler(0f, CraneRestYaw, 0f);

            var line = new MeshKit();
            line.Box(p.Rope, new Vector3(0f, -0.5f, 0f), new Vector3(0.045f, 1f, 0.045f));
            Transform rope = Part("Halat", root.transform, line, default, true, "CraneRope").transform;

            Transform net = CraneNet(root.transform, out Transform bag, out GameObject[] catchFish);
            Vector3 hang = tip.position;
            rope.position = hang;
            rope.localScale = new Vector3(1f, hang.y - 3.9f, 1f);
            net.position = new Vector3(hang.x, 3.9f, hang.z);

            Vector3 dip = CranePost + Quaternion.Euler(0f, CraneRestYaw, 0f) * new Vector3(reach, 0f, 0f);
            dip.y = 0.05f;
            Transform water = Empty("SuNoktasi", root.transform, dip).transform;
            Vector3[] around =
            {
                new Vector3(1.25f, 0f, 0.4f), new Vector3(0.4f, 0f, 1.2f), new Vector3(-0.6f, 0f, 0.95f),
                new Vector3(1.05f, 0f, -0.55f)
            };
            var splashes = new Transform[around.Length];
            for (int i = 0; i < splashes.Length; i++)
                splashes[i] = Empty("Sicrama" + i, root.transform, dip + around[i]).transform;

            Transform spot = Empty("Nokta", root.transform, CraneSpot).transform;
            Transform marker = FloorRing(root.transform, CraneSpot, 0.85f, p.Marker, "CraneRing");

            RectTransform prompt = ui.WorldPanel("VincGosterge", root.transform, CraneSpot + new Vector3(-1.35f, 1.9f, 0.6f),
                new Vector2(120f, 120f), 0.95f, camera);
            ui.Image("Zemin", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, prompt.sizeDelta, ui.Disc, HarborUi.Ink);
            Image fill = ui.Image("Dolum", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 116f), ui.Ring,
                HarborHud.GoldColor);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 0f;
            Image icon = ui.Image("Balik", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f), ui.Fish,
                Color.white);
            Image cap = ui.Image("Tus", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f), ui.Panel,
                new Color(0.96f, 0.97f, 1f));
            ui.Text("Harf", cap.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f), "E", 50f,
                new Color(0.08f, 0.15f, 0.25f));
            prompt.gameObject.SetActive(false);

            var crane = root.AddComponent<NetCrane>();
            Set(crane, "harbor", harbor);
            Set(crane, "player", player);
            Set(crane, "basket", basket);
            Set(crane, "effects", effects);
            Set(crane, "sounds", sounds);
            Set(crane, "hud", hud);
            Set(crane, "cameraRig", cameraRig);
            Set(crane, "spot", spot);
            Set(crane, "marker", marker);
            Set(crane, "arm", arm);
            Set(crane, "tip", tip);
            Set(crane, "rope", rope);
            Set(crane, "net", net);
            Set(crane, "bag", bag);
            Set(crane, "fish", catchFish);
            Set(crane, "wheel", wheel);
            Set(crane, "water", water);
            Set(crane, "splashes", splashes);
            Set(crane, "view", Empty("Bakis", root.transform, new Vector3(7.5f, 2f, -6f)).transform);
            Set(crane, "restYaw", CraneRestYaw);
            Set(crane, "dumpYaw", dumpYaw);
            Set(crane, "prompt", prompt.gameObject);
            Set(crane, "keyCap", cap.rectTransform);
            Set(crane, "fishIcon", icon.gameObject);
            Set(crane, "fill", fill);
            return crane;
        }

        // Ağ: askı ipleri, ahşap çember, ip örgülü kese ve içinde dört türden balık.
        private Transform CraneNet(Transform parent, out Transform bag, out GameObject[] catchFish)
        {
            const float rim = 0.92f;
            const float drop = 0.55f;
            const float depth = 1.05f;
            const int ribs = 10;

            Transform net = Empty("Ag", parent).transform;
            var hoop = new MeshKit();
            var weave = new MeshKit();
            for (int i = 0; i < ribs; i++)
            {
                float a = i / (float)ribs * Mathf.PI * 2f;
                float b = (i + 1) / (float)ribs * Mathf.PI * 2f;

                Vector3 At(float angle, int step)
                {
                    float u = step / 3f;
                    float r = rim * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u * 0.96f));
                    return new Vector3(Mathf.Cos(angle) * r, -depth * u, Mathf.Sin(angle) * r);
                }

                var lift = new Vector3(0f, -drop, 0f);
                hoop.Beam(p.WoodDark, At(a, 0) + lift, At(b, 0) + lift, 0.07f);
                if (i % 3 == 0) hoop.Beam(p.Rope, Vector3.zero, At(a, 0) + lift, 0.035f);
                for (int s = 0; s < 3; s++) weave.Beam(p.Net, At(a, s), At(a, s + 1), 0.026f);
                for (int s = 1; s <= 3; s++) weave.Beam(p.Net, At(a, s), At(b, s), 0.022f);
            }

            Part("Cember", net, hoop, default, true, "CraneHoop");
            bag = Part("Kese", net, weave, new Vector3(0f, -drop, 0f), true, "CraneBag").transform;

            // Sepete dökülme sırası tür tür ilerler; ağda ise renkler karışık dursun diye yerler dağıtılır.
            var places = new Vector3[16];
            for (int i = 0; i < places.Length; i++)
            {
                int layer = i < 4 ? 0 : i < 10 ? 1 : 2;
                int count = layer == 0 ? 4 : 6;
                int j = layer == 0 ? i : layer == 1 ? i - 4 : i - 10;
                float r = layer == 0 ? 0.3f : layer == 1 ? 0.58f : 0.52f;
                float angle = (j / (float)count + layer * 0.09f) * Mathf.PI * 2f;
                places[i] = new Vector3(Mathf.Cos(angle) * r, -1.4f + layer * 0.34f, Mathf.Sin(angle) * r);
            }

            int[] spot = { 3, 12, 6, 15, 1, 9, 13, 4, 10, 0, 7, 14, 2, 11, 5, 8 };
            catchFish = new GameObject[16];
            for (int i = 0; i < catchFish.Length; i++)
            {
                int kind = i / 4;
                Mesh mesh = kind == 3 ? squidMesh : kind == 2 ? crabMesh : fishMesh;
                Material[] look = kind == 3 ? squidMaterials : kind == 2 ? crabMaterials : kind == 1 ? bassMaterials : fishMaterials;
                catchFish[i] = Instance("AgBaligi" + i, net, mesh, look, places[spot[i]]);
                catchFish[i].transform.localScale = Vector3.one * (kind == 3 ? 0.88f : 0.96f);
                catchFish[i].SetActive(false);
            }

            return net;
        }
    }
}

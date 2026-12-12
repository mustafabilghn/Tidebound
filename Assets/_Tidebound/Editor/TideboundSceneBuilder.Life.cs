using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>Ortamı canlandıranlar: konan martılar, yelkenliler, yengeçler, kelebekler, baca dumanı ve sesler.</summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Ortam seslerinin geldiği nesneler; kurulum sırasında toplanır.
        private readonly List<Transform> gullVoices = new List<Transform>();
        private readonly List<Transform> treeVoices = new List<Transform>();
        private readonly List<Transform> buoyVoices = new List<Transform>();
        private readonly List<BoatMotion> boatMotions = new List<BoatMotion>();

        private Mesh gullBody;
        private Material[] gullBodyMaterials;
        private Mesh[] gullWings;
        private Material[] gullWingMaterials;

        private void BuildGullMeshes()
        {
            var body = new MeshKit();
            body.Ball(p.White, Vector3.zero, new Vector3(0.14f, 0.13f, 0.34f));
            body.Ball(p.White, new Vector3(0f, 0.08f, 0.31f), Vector3.one * 0.1f);
            body.Frustum(p.Orange, new Vector3(0f, 0.07f, 0.39f), 0.04f, 0.005f, 0.15f, 5, Quaternion.Euler(90f, 0f, 0f));
            body.Sheet(p.White, new Vector3(0f, 0f, -0.25f), new Vector3(-0.14f, 0f, -0.52f), new Vector3(0.14f, 0f, -0.52f));
            gullBody = HarborAssets.Save("Gull", body.ToMesh("Gull"));
            gullBodyMaterials = body.Materials;

            gullWings = new Mesh[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var wing = new MeshKit();
                wing.Sheet(p.White, new Vector3(0f, 0f, 0.15f), new Vector3(s * 0.5f, 0f, 0.02f), new Vector3(0f, 0f, -0.16f));
                wing.Sheet(p.RockLight, new Vector3(s * 0.5f, 0f, 0.02f), new Vector3(s * 0.85f, 0f, -0.18f), new Vector3(s * 0.25f, 0f, -0.07f));
                gullWings[i] = HarborAssets.Save("GullWing" + i, wing.ToMesh("GullWing" + i));
                gullWingMaterials = wing.Materials;
            }
        }

        private GameObject GullModel(Transform parent, Vector3 position, out Transform left, out Transform right)
        {
            GameObject gull = Instance("Marti", parent, gullBody, gullBodyMaterials, position, false);
            left = Instance("SolKanat", gull.transform, gullWings[0], gullWingMaterials, new Vector3(-0.08f, 0.03f, 0f), false).transform;
            right = Instance("SagKanat", gull.transform, gullWings[1], gullWingMaterials, new Vector3(0.08f, 0.03f, 0f), false).transform;
            gullVoices.Add(gull.transform);
            return gull;
        }

        private void BuildLife(Transform player)
        {
            Transform life = Empty("Canlilar", world).transform;

            // Babalara ve çatıya konan martılar.
            Vector3 roof = new Vector3(-9.1f, 4.07f, 4.45f) + Quaternion.Euler(0f, 14f, 0f) * new Vector3(-0.8f, 0f, 0f);
            Perch(life, player, new Vector3(1.1f, 0.87f, -1.72f), 150f);
            Perch(life, player, new Vector3(5.2f, 0.87f, -4.7f), 250f);
            Perch(life, player, new Vector3(-3.9f, 0.87f, 3.32f), 20f);
            Perch(life, player, roof, 200f);

            Sailboat(life, 0, p.Coral, new Vector3(-27f, 0f, 29f), new Vector2(5f, 4f), 6f, 40f);
            Sailboat(life, 2, p.Teal, new Vector3(13f, 0f, -29f), new Vector2(7f, 2.5f), 4.5f, 300f);

            Crab(oldYard, player, new Vector3(-10.2f, 0.62f, -1.7f), 1f);
            Crab(life, player, new Vector3(-6.1f, 0.62f, 0.3f), 0.6f);

            Butterfly(life, player, 0, p.Orange, new Vector3(-11f, 0.95f, 2.9f));
            Butterfly(life, player, 1, p.Yellow, new Vector3(-7.9f, 1f, 5f));
            Butterfly(life, player, 2, p.Pink, new Vector3(-11.4f, 0.95f, 1.1f));
            Butterfly(life, player, 3, p.Blue, new Vector3(-6.4f, 1f, 2.6f));

            ChimneySmoke(life, new Vector3(-9.1f, 0.6f, 4.45f) + Quaternion.Euler(0f, 14f, 0f) * new Vector3(0.95f, 3.6f, 0.35f));

            FishingGround("SigSular", new Vector3(12.5f, 0f, -7.5f), 3f, 0, 0f);
            FishingGround("KuzeyKoyu", new Vector3(-13f, 0f, 13f), 3f, 0, 0f);
        }

        private void Perch(Transform parent, Transform player, Vector3 position, float yaw)
        {
            GameObject gull = GullModel(parent, position, out Transform left, out Transform right);
            gull.name = "KonanMarti";
            gull.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // Kanatlar kapalı başlar (Play modunda PerchedGull yönetir).
            left.localRotation = Quaternion.Euler(0f, -76f, 8f);
            right.localRotation = Quaternion.Euler(0f, 76f, -8f);
            left.localScale = right.localScale = new Vector3(0.62f, 1f, 0.8f);
            var perched = gull.AddComponent<PerchedGull>();
            Set(perched, "player", player);
            Set(perched, "sounds", sounds);
            Set(perched, "leftWing", left);
            Set(perched, "rightWing", right);
        }

        private void Sailboat(Transform parent, int index, Material sail, Vector3 center, Vector2 radius, float speed, float angle)
        {
            var kit = new MeshKit();
            kit.Hull(p.White, p.PlankA, CustomerHull);
            kit.Beam(p.WoodDark, new Vector3(0f, 0.5f, 0.25f), new Vector3(0f, 3.4f, 0.25f), 0.1f);
            kit.Sheet(sail, new Vector3(0f, 3.3f, 0.18f), new Vector3(0f, 0.95f, 0.18f), new Vector3(0f, 0.95f, -1.45f));
            kit.Sheet(p.Cream, new Vector3(0f, 2.8f, 0.36f), new Vector3(0f, 0.9f, 0.36f), new Vector3(0f, 0.9f, 1.75f));

            GameObject boat = Part("Yelkenli" + index, parent, kit, default, true, "Sailboat" + index);
            float a = angle * Mathf.Deg2Rad;
            boat.transform.localPosition = center + new Vector3(Mathf.Cos(a) * radius.x, 0f, Mathf.Sin(a) * radius.y);
            var cruiser = boat.AddComponent<Cruiser>();
            Set(cruiser, "center", center);
            Set(cruiser, "radius", radius);
            Set(cruiser, "degreesPerSecond", speed);
            Set(cruiser, "startAngle", angle);
        }

        private void Crab(Transform parent, Transform player, Vector3 home, float radius)
        {
            var kit = new MeshKit();
            kit.Ball(p.Red, new Vector3(0f, 0.09f, 0f), new Vector3(0.17f, 0.08f, 0.12f));
            for (int side = -1; side <= 1; side += 2)
            {
                kit.Beam(p.White, new Vector3(side * 0.05f, 0.14f, 0.09f), new Vector3(side * 0.06f, 0.21f, 0.11f), 0.025f);
                kit.Ball(p.RockDark, new Vector3(side * 0.06f, 0.22f, 0.11f), Vector3.one * 0.022f);
                kit.Beam(p.Coral, new Vector3(side * 0.12f, 0.08f, 0.07f), new Vector3(side * 0.2f, 0.11f, 0.17f), 0.04f);
                kit.Ball(p.Red, new Vector3(side * 0.21f, 0.12f, 0.2f), new Vector3(0.06f, 0.045f, 0.07f));
                for (int leg = 0; leg < 3; leg++)
                    kit.Beam(p.Coral, new Vector3(side * 0.13f, 0.08f, 0.02f - leg * 0.06f),
                        new Vector3(side * 0.25f, 0.01f, 0.03f - leg * 0.08f), 0.028f);
            }

            GameObject crab = Part("Yengec", parent, kit, home, true, "Crab");
            Wander(crab, player, radius, 0.45f, new Vector2(0.5f, 2.5f), 0f, 90f, 1.3f);
        }

        private void Butterfly(Transform parent, Transform player, int index, Material color, Vector3 home)
        {
            var body = new MeshKit();
            body.Beam(p.WoodDark, new Vector3(0f, 0f, -0.06f), new Vector3(0f, 0f, 0.07f), 0.025f);
            GameObject butterfly = Part("Kelebek" + index, parent, body, home, false, "ButterflyBody");
            dayLife.Add(butterfly);
            var wings = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var wing = new MeshKit();
                wing.Sheet(color, new Vector3(0f, 0f, 0.05f), new Vector3(s * 0.17f, 0f, 0.11f), new Vector3(s * 0.12f, 0f, -0.01f));
                wing.Sheet(color, new Vector3(0f, 0f, 0f), new Vector3(s * 0.12f, 0f, -0.01f), new Vector3(s * 0.09f, 0f, -0.1f));
                wings[i] = Part(i == 0 ? "SolKanat" : "SagKanat", butterfly.transform, wing, default, false,
                    "ButterflyWing" + index + "_" + i).transform;
            }

            Wander(butterfly, player, 1.1f, 0.8f, new Vector2(0f, 0.6f), 0.55f, 0f, 0f, wings);
        }

        private static void Wander(GameObject owner, Transform player, float radius, float speed, Vector2 pause, float lift,
            float sideways, float scare, Transform[] wings = null)
        {
            var wanderer = owner.AddComponent<Wanderer>();
            Set(wanderer, "player", player);
            Set(wanderer, "radius", radius);
            Set(wanderer, "speed", speed);
            Set(wanderer, "pause", pause);
            Set(wanderer, "lift", lift);
            Set(wanderer, "sideways", sideways);
            Set(wanderer, "scareRadius", scare);
            Set(wanderer, "wings", wings ?? new Transform[0]);
        }

        private void ChimneySmoke(Transform parent, Vector3 position)
        {
            Material smoke = HarborAssets.Lit("Smoke", new Color(0.86f, 0.87f, 0.88f), 0f, new Color(0.16f, 0.16f, 0.17f));
            ParticleSystem system = Particles("BacaDumani", parent, dropMesh, smoke);
            system.transform.position = position;

            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.34f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 3f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.06f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1.4f, new AnimationCurve(new Keyframe(0f, 0.35f),
                new Keyframe(0.6f, 1f), new Keyframe(1f, 0f)));
            ParticleSystem.VelocityOverLifetimeModule drift = system.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(0.28f);
            drift.y = new ParticleSystem.MinMaxCurve(0f);
            drift.z = new ParticleSystem.MinMaxCurve(0.08f);
        }

        /// <summary>Ortam seslerini, bütün tekne ve canlılar kurulduktan sonra bağlar.</summary>
        private void BuildSoundscape(GameObject owner, Transform player)
        {
            Set(sounds, "ear", player);
            Set(sounds, "view", camera);
            Set(sounds, "catchClip", HarborAssets.Load<AudioClip>("Assets/ThirdParty/Pixabay/water-splash-46402.mp3"));
            Set(sounds, "splashClip", HarborAssets.Load<AudioClip>(HarborAssets.Root + "/Audio/FishSplash.wav"));
            Set(sounds, "plateClip", HarborAssets.Load<AudioClip>("Assets/ThirdParty/Pixabay/plate-on-table.wav"));
            Set(sounds, "pageClip", HarborAssets.Load<AudioClip>("Assets/ThirdParty/Pixabay/turnpage-99756.mp3"));
            Set(sounds, "digClips", new[] { 1, 2, 3, 4, 5, 6, 7 }.Select(n => HarborAssets.Load<AudioClip>($"Assets/ThirdParty/Pixabay/dig-{n}.wav")).ToArray());

            var ambience = owner.AddComponent<HarborAmbience>();
            Set(ambience, "sounds", sounds);
            Set(ambience, "cycle", cycle);
            Set(ambience, "player", player);
            Set(ambience, "gulls", gullVoices.ToArray());
            Set(ambience, "trees", treeVoices.ToArray());
            Set(ambience, "buoys", buoyVoices.ToArray());
            Set(ambience, "boats", boatMotions.ToArray());
        }
    }
}

using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Oynanış nesneleri: oyuncu ve sepeti, balık noktası, tezgâh, para, çalışanlar, tekneler, satın alma noktaları
    /// ve Levrek İskelesi.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Balık noktası ön iskelenin ucunda, tezgâh arka sağda: aradaki yol oyuncuyu hareket ettirir.
        private static readonly Vector3 SpawnPoint = new Vector3(2.9f, DeckY, -0.45f);
        // Oyuncu iskelenin ucuna, güneye (kameraya doğru) bakarak balık tutar.
        private static readonly Vector3 SpotPosition = new Vector3(3.9f, DeckY, -5.3f);
        private static readonly Vector3 WaterPoint = new Vector3(3.9f, 0.06f, -8.45f);
        private static readonly Vector3 BoatPadPosition = new Vector3(-2.7f, DeckY, 0.45f);
        private static readonly Vector3 CounterPosition = new Vector3(4.5f, DeckY, 2.35f);
        private static readonly Vector3 CounterDrop = new Vector3(4.4f, DeckY, 0.95f);
        private static readonly Vector3 MoneyPosition = new Vector3(2.2f, DeckY, 1.95f);
        private static readonly Vector3 CashierPosition = new Vector3(2.55f, DeckY, 2.95f);
        // Levrek Koyu yükseltmeleri tek noktada sırayla belirir; kasiyer paranın hemen güneyinde durur.
        private static readonly Vector3 BassPadPosition = new Vector3(-3.5f, DeckY, -6.7f);
        private static readonly Vector3 BassCashierPosition = new Vector3(-5.3f, DeckY, -7.5f);
        private static readonly Vector3 CustomerDock = new Vector3(7.4f, 0f, 0.7f);
        private static readonly Vector3 BoatDock = new Vector3(0.85f, 0f, 4.75f);
        private static readonly Vector3 BoatGround = new Vector3(11.2f, 0f, 10.4f);

        private const string CharacterModel = "Assets/ThirdParty/KayKit/Adventurers/Characters/Rogue.fbx";

        // ---------------------------------------------------------------- Karakterler

        /// <summary>look boşsa görünümü çağıran taraf verir (oyuncu: <see cref="FishermanLook"/>).</summary>
        private GameObject Character(Transform parent, NpcLook look, out Animator animator, float scale = 0.85f)
        {
            var prefab = HarborAssets.Load<GameObject>(CharacterModel);
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            character.transform.SetParent(parent, false);
            character.transform.localScale = Vector3.one * scale;
            if (look != null) TownsfolkLook.Apply(character, look, scale);

            animator = character.GetComponent<Animator>();
            if (animator == null) animator = character.AddComponent<Animator>();
            animator.runtimeAnimatorController = HarborAssets.FisherAnimator();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return character;
        }

        private static Transform Bone(Transform character, string name)
        {
            Transform bone = character.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            if (bone == null) throw new System.InvalidOperationException("Kemik bulunamadı: " + name);
            return bone;
        }

        // ---------------------------------------------------------------- Oyuncu, olta ve sepet

        private DiverLook diverLook;

        private HarborPlayer BuildPlayer(out FishingRig rig)
        {
            var root = Empty("Balikci", null, SpawnPoint);
            var pivot = Empty("Model", root.transform);
            pivot.transform.localRotation = Quaternion.Euler(0f, 190f, 0f);
            GameObject character = Character(pivot.transform, null, out Animator animator);
            FishermanLook.Apply(character);
            // Dalış kıyafeti balıkçı mesh'lerinden, karakter henüz bağlanma pozundayken üretilir.
            diverLook = DiverLook.Build(character);
            // Hızlı Çizmeler bu parçaların malzemesini değiştirir (kapalı pelerin hariç).
            playerSkin = character.GetComponentsInChildren<SkinnedMeshRenderer>();

            var player = root.AddComponent<HarborPlayer>();
            Set(player, "harbor", harbor);
            Set(player, "walkArea", walkArea);
            Set(player, "cameraRig", cameraRig);
            Set(player, "model", pivot.transform);
            Set(player, "animator", animator);

            rig = BuildRig(root, pivot.transform, character.transform);
            return player;
        }

        private void BasketMesh(MeshKit kit, float bottom, float top, float height)
        {
            kit.Frustum(p.PlankB, Vector3.zero, bottom, top, height, 10, Quaternion.identity, p.WoodDark);
            kit.Cylinder(p.Rope, new Vector3(0f, height - 0.04f, 0f), top + 0.025f, 0.07f, 10, p.WoodDark);
            kit.Cylinder(p.Rope, new Vector3(0f, height * 0.4f, 0f), Mathf.Lerp(bottom, top, 0.45f) + 0.015f, 0.05f, 10);
        }

        private GameObject[] FishColumn(Transform parent, int count, float start, float rise, float scale, string name)
        {
            var slots = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                slots[i] = Instance(name + i, parent, fishMesh, fishMaterials,
                    new Vector3(i % 2 == 0 ? 0.03f : -0.03f, start + i * rise, 0f));
                slots[i].transform.localRotation = Quaternion.Euler(0f, 90f + (i % 2 == 0 ? 14f : 194f), 82f);
                slots[i].transform.localScale = Vector3.one * scale;
                slots[i].SetActive(false);
            }

            return slots;
        }

        /// <summary>
        /// Sırt küfesi: daha geniş örgü gövde, iki sırtlık direği, dibinde rulo örtü, pirinç çember, yan keseler.
        /// </summary>
        private void PackBasketMesh(MeshKit kit, float s)
        {
            kit.Frustum(p.PlankC, Vector3.zero, 0.3f * s, 0.4f * s, 0.64f * s, 10, Quaternion.identity, p.WoodDark);
            kit.Cylinder(p.Gold, new Vector3(0f, 0.6f, 0f) * s, 0.43f * s, 0.07f * s, 10, p.WoodDark);
            kit.Cylinder(p.Teal, new Vector3(0f, 0.28f, 0f) * s, 0.37f * s, 0.13f * s, 10);
            kit.Cylinder(p.WoodDark, new Vector3(0f, -0.03f, 0f) * s, 0.32f * s, 0.09f * s, 10);
            for (int side = -1; side <= 1; side += 2)
            {
                // Balık yığınını iki yandan tutan sırtlık direği ve pirinç başlığı; dış yanda kapaklı kese.
                kit.Beam(p.WoodDark, new Vector3(side * 0.37f, -0.08f, 0.05f) * s, new Vector3(side * 0.47f, 1.2f, 0.05f) * s,
                    0.085f * s);
                kit.Ball(p.Gold, new Vector3(side * 0.474f, 1.25f, 0.05f) * s, Vector3.one * (0.085f * s));
                kit.Box(p.Red, new Vector3(side * 0.455f, 0.98f, 0.05f) * s, new Vector3(0.12f, 0.09f, 0.13f) * s);
                kit.Box(p.PlankB, new Vector3(side * 0.4f, 0.2f, -0.2f) * s, new Vector3(0.18f, 0.26f, 0.22f) * s);
                kit.Box(p.Red, new Vector3(side * 0.41f, 0.34f, -0.2f) * s, new Vector3(0.2f, 0.07f, 0.24f) * s);
            }

            // Dibine kayışlarla bağlanmış rulo örtü; balıkları kapatmaz.
            kit.Beam(p.Red, new Vector3(-0.42f, 0.02f, -0.36f) * s, new Vector3(0.42f, 0.02f, -0.36f) * s, 0.19f * s);
            for (int side = -1; side <= 1; side += 2)
                kit.Beam(p.Rope, new Vector3(side * 0.22f - 0.03f, 0.02f, -0.36f) * s,
                    new Vector3(side * 0.22f + 0.03f, 0.02f, -0.36f) * s, 0.215f * s);
        }

        private FishStack BuildBasket(HarborPlayer player, out GameObject small, out GameObject big, out GameObject pack)
        {
            // Balık yığını (kök) şapkanın arka siperinden geride durur; sepetler sırta yaslansın diye biraz önde.
            Transform root = Empty("Sepet", player.Model, new Vector3(0f, 0.66f, -0.70f)).transform;

            var little = new MeshKit();
            BasketMesh(little, 0.2f, 0.27f, 0.42f);
            small = Part("KucukSepet", root, little, new Vector3(0f, 0f, 0.15f), true, "BasketSmall");
            var large = new MeshKit();
            BasketMesh(large, 0.26f, 0.38f, 0.58f);
            big = Part("BuyukSepet", root, large, new Vector3(0f, -0.08f, 0.09f), true, "BasketBig");
            big.SetActive(false);
            var frame = new MeshKit();
            PackBasketMesh(frame, 1f);
            pack = Part("SirtKufesi", root, frame, new Vector3(0f, -0.14f, 0.06f), true, "BasketPack");
            pack.SetActive(false);

            int capacity = Mathf.Max(harbor.Config.packBasketCapacity,
                Mathf.Max(harbor.Config.basketCapacity, harbor.Config.bigBasketCapacity));
            GameObject[] slots = FishColumn(root, capacity, 0.5f, 0.14f, 0.8f, "SepetBaligi");
            Transform mouth = Empty("Agiz", root, new Vector3(0f, 0.8f, 0f)).transform;

            FishStack stack = Stack(root.gameObject, FishSource.Basket, FishKind.Sardine, root, mouth, slots);
            Set(stack, "sardineLook", fishMaterials);
            Set(stack, "bassLook", bassMaterials);
            Set(stack, "crabLook", crabMaterials);
            Set(stack, "squidLook", squidMaterials);
            var places = new Vector3[capacity];
            for (int i = 0; i < places.Length; i++)
                places[i] = new Vector3(i % 2 == 0 ? -0.15f : 0.15f, 0.53f + i / 2 * 0.12f + i % 2 * 0.05f,
                    i % 4 < 2 ? 0.07f : -0.03f);
            Set(stack, "packPlaces", places);
            return stack;
        }

        private FishStack Stack(GameObject owner, FishSource source, FishKind kind, Transform body, Transform mouth,
            GameObject[] slots)
        {
            var stack = owner.AddComponent<FishStack>();
            Set(stack, "harbor", harbor);
            Set(stack, "effects", effects);
            Set(stack, "source", source);
            Set(stack, "kind", kind);
            Set(stack, "body", body);
            Set(stack, "mouth", mouth);
            Set(stack, "fishSlots", slots);
            Set(stack, "fishMesh", fishMesh);
            Set(stack, "crabMesh", crabMesh);
            Set(stack, "squidMesh", squidMesh);
            return stack;
        }

        private FishingRig BuildRig(GameObject playerRoot, Transform model, Transform character)
        {
            const float length = 2.2f;
            Transform rod = Empty("Olta", playerRoot.transform).transform;

            var plain = new MeshKit();
            plain.Beam(p.WoodDark, new Vector3(0f, 0f, -0.3f), new Vector3(0f, 0f, 0.35f), 0.09f);
            plain.Beam(p.PlankB, new Vector3(0f, 0f, 0.35f), new Vector3(0f, 0f, length), 0.05f);
            GameObject basicRod = Part("BasitOlta", rod, plain, default, true, "RodBasic");

            var fine = new MeshKit();
            fine.Beam(p.Straw, new Vector3(0f, 0f, -0.36f), new Vector3(0f, 0f, 0.28f), 0.12f);
            fine.Beam(p.Teal, new Vector3(0f, 0f, 0.28f), new Vector3(0f, 0f, 1.45f), 0.085f);
            fine.Beam(p.Orange, new Vector3(0f, 0f, 1.45f), new Vector3(0f, 0f, length), 0.055f);
            fine.Frustum(p.Gold, new Vector3(-0.1f, -0.11f, 0.22f), 0.13f, 0.13f, 0.2f, 10, Quaternion.Euler(0f, 0f, -90f));
            for (int i = 0; i < 3; i++)
                fine.Box(p.Gold, new Vector3(0f, -0.07f, 0.65f + i * 0.6f), new Vector3(0.1f, 0.09f, 0.05f));
            GameObject upgradedRod = Part("GelismisOlta", rod, fine, default, true, "RodUpgraded");
            upgradedRod.SetActive(false);

            // Çift Olta: lacivert gövde, altın makara ve ikinci bir uç.
            var twin = new MeshKit();
            twin.Beam(p.WoodDark, new Vector3(0f, 0f, -0.36f), new Vector3(0f, 0f, 0.28f), 0.12f);
            twin.Beam(p.Navy, new Vector3(0f, 0f, 0.28f), new Vector3(0f, 0f, 1.3f), 0.085f);
            twin.Beam(p.Red, new Vector3(0f, 0f, 1.3f), new Vector3(0f, 0f, length), 0.055f);
            twin.Beam(p.Teal, new Vector3(0f, 0f, 1.0f), new Vector3(0.4f, 0.1f, 1.75f), 0.05f);
            twin.Ball(p.Levrek, new Vector3(0.41f, 0.1f, 1.78f), Vector3.one * 0.07f);
            twin.Frustum(p.Gold, new Vector3(-0.1f, -0.11f, 0.22f), 0.14f, 0.14f, 0.22f, 10, Quaternion.Euler(0f, 0f, -90f));
            for (int i = 0; i < 3; i++)
                twin.Box(p.Gold, new Vector3(0f, -0.07f, 0.6f + i * 0.5f), new Vector3(0.1f, 0.09f, 0.05f));
            GameObject bassRod = Part("CiftOlta", rod, twin, default, true, "RodBass");
            bassRod.SetActive(false);

            Transform floatBody = Empty("Samandira", world, WaterPoint).transform;
            var small = new MeshKit();
            small.Ball(p.Red, new Vector3(0f, 0.04f, 0f), Vector3.one * 0.12f);
            small.Beam(p.White, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.26f, 0f), 0.04f);
            GameObject basicFloat = Part("BasitSamandira", floatBody, small, default, true, "FloatBasic");
            var big = new MeshKit();
            big.Frustum(p.White, new Vector3(0f, -0.12f, 0f), 0.08f, 0.22f, 0.15f, 10, Quaternion.identity);
            big.Frustum(p.Red, new Vector3(0f, 0.03f, 0f), 0.22f, 0.07f, 0.18f, 10, Quaternion.identity);
            big.Beam(p.Gold, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.46f, 0f), 0.045f);
            big.Ball(p.Gold, new Vector3(0f, 0.48f, 0f), Vector3.one * 0.07f);
            GameObject upgradedFloat = Part("GelismisSamandira", floatBody, big, default, true, "FloatUpgraded");
            upgradedFloat.SetActive(false);
            var gilded = new MeshKit();
            gilded.Frustum(p.White, new Vector3(0f, -0.12f, 0f), 0.08f, 0.24f, 0.15f, 10, Quaternion.identity);
            gilded.Frustum(p.Green, new Vector3(0f, 0.03f, 0f), 0.24f, 0.07f, 0.18f, 10, Quaternion.identity);
            gilded.Beam(p.Gold, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.5f, 0f), 0.045f);
            gilded.Ball(p.Orange, new Vector3(0f, 0.52f, 0f), Vector3.one * 0.08f);
            GameObject bassFloat = Part("LevrekSamandira", floatBody, gilded, default, true, "FloatBass");
            bassFloat.SetActive(false);
            floatBody.gameObject.SetActive(false);

            var line = Empty("Misina", world).AddComponent<LineRenderer>();
            line.sharedMaterial = p.Line;
            line.widthMultiplier = 0.025f;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            rod.gameObject.SetActive(false);

            var rig = playerRoot.AddComponent<FishingRig>();
            Set(rig, "model", model);
            Set(rig, "upperArmRight", Bone(character, "upperarm.r"));
            Set(rig, "lowerArmRight", Bone(character, "lowerarm.r"));
            Set(rig, "handRight", Bone(character, "handslot.r"));
            Set(rig, "upperArmLeft", Bone(character, "upperarm.l"));
            Set(rig, "lowerArmLeft", Bone(character, "lowerarm.l"));
            Set(rig, "handLeft", Bone(character, "handslot.l"));
            Set(rig, "rod", rod);
            Set(rig, "rodLength", length);
            Set(rig, "basicRod", basicRod);
            Set(rig, "upgradedRod", upgradedRod);
            Set(rig, "floatBody", floatBody);
            Set(rig, "basicFloat", basicFloat);
            Set(rig, "upgradedFloat", upgradedFloat);
            Set(rig, "bassRod", bassRod);
            Set(rig, "bassFloat", bassFloat);
            Set(rig, "line", line);
            return rig;
        }

        // ---------------------------------------------------------------- Balık noktası

        private FishingSpot BuildFishing(HarborPlayer player, FishingRig rig, FishStack basket, out GameObject[] basicGear,
            out GameObject[] upgradedGear)
        {
            FishingSpot spot = Spot("BalikNoktasi", FishKind.Sardine, SpotPosition, WaterPoint, player, rig, basket);

            // Başlangıç ekipmanı: kova ve halat.
            var basicAt = new Vector3(4.9f, DeckY, -2.7f);
            var bucket = new MeshKit();
            bucket.Frustum(p.Metal, Vector3.zero, 0.2f, 0.28f, 0.42f, 9, Quaternion.identity, p.RockDark);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                float b = (i + 1) / 10f * Mathf.PI * 2f;
                var c = new Vector3(-0.05f, 0.05f, -0.6f);
                bucket.Beam(p.Rope, c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.22f,
                    c + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.22f, 0.08f);
            }

            GameObject basic = Part("TemelEkipman", world, bucket, basicAt, true, "GearBasic");
            Block(basicAt.x, basicAt.z, 0.25f);

            // Gelişmiş ekipman: iskele kenarında ağ sehpası, dolu sepetler ve suda ağ halkası.
            var rackAt = new Vector3(5.07f, DeckY, -4.1f);
            var rack = new MeshKit();
            foreach (float x in new[] { -0.65f, 0.62f })
            {
                rack.Beam(p.Teal, new Vector3(x, 0f, -0.05f), new Vector3(x, 1.12f, -0.05f), 0.13f);
                rack.Ball(p.Gold, new Vector3(x, 1.22f, -0.05f), Vector3.one * 0.12f);
            }

            rack.Beam(p.Teal, new Vector3(-0.72f, 1.02f, -0.05f), new Vector3(0.69f, 1.02f, -0.05f), 0.1f);
            NetGrid(rack, p.Net, new Vector3(-0.58f, 0.98f, -0.12f), new Vector3(1.15f, 0f, 0f), new Vector3(0f, -0.72f, 0f), 7, 4, 0.1f);
            for (int i = 0; i < 4; i++)
                rack.Ball(i % 2 == 0 ? p.Orange : p.Red, new Vector3(-0.45f + i * 0.31f, 0.93f, -0.15f), Vector3.one * 0.11f);
            GameObject upgraded = Part("GelismisEkipman", world, rack, rackAt, true, "GearUpgraded");
            upgraded.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            upgraded.SetActive(false);

            var hoop = new MeshKit();
            const int sides = 14;
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float b = (i + 1) / (float)sides * Mathf.PI * 2f;
                var from = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.05f;
                var to = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 1.05f;
                hoop.Beam(p.Net, from, to, 0.07f);
                if (i % 2 == 0) hoop.Ball(p.Orange, from, Vector3.one * 0.15f);
            }

            for (int i = -2; i <= 2; i++)
            {
                float offset = i * 0.36f;
                float half = Mathf.Sqrt(1.05f * 1.05f - offset * offset);
                hoop.Beam(p.Net, new Vector3(offset, -0.01f, -half), new Vector3(offset, -0.01f, half), 0.025f);
                hoop.Beam(p.Net, new Vector3(-half, -0.01f, offset), new Vector3(half, -0.01f, offset), 0.025f);
            }

            GameObject floating = Part("SudakiAg", world, hoop, new Vector3(WaterPoint.x, 0.07f, WaterPoint.z), false, "FloatingNet");
            var bob = floating.AddComponent<Bobber>();
            Set(bob, "height", 0.05f);
            Set(bob, "tilt", 1.5f);
            floating.SetActive(false);

            basicGear = new[] { basic };
            upgradedGear = new[] { upgraded, floating };

            return spot;
        }

        // ---------------------------------------------------------------- Tezgâh, sandık ve para

        /// <summary>Zeminde yürüyerek kullanılan aktarma halkası.</summary>
        private Transform FloorRing(Transform parent, Vector3 position, float radius, Material material, string meshName)
        {
            var kit = new MeshKit();
            kit.Ring(material, Vector3.zero, radius - 0.12f, radius, 26);
            GameObject ring = Part("Halka", parent, kit, default, false, meshName);
            ring.transform.position = position + new Vector3(0f, 0.014f, 0f);
            return ring.transform;
        }

        private FishStack BuildCounter(string name, FishKind kind, Vector3 position, Material top, Material skin,
            Material[] look, string meshName)
        {
            var root = Empty(name, world, position);
            var kit = new MeshKit();
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                kit.Box(p.WoodDark, new Vector3(x * 0.95f, 0.3f, z * 0.38f), new Vector3(0.14f, 0.6f, 0.14f));
            kit.Box(p.PlankB, new Vector3(0f, 0.34f, 0f), new Vector3(1.9f, 0.4f, 0.76f));
            kit.Box(top, new Vector3(0f, 0.62f, 0f), new Vector3(2.2f, 0.14f, 1.02f));
            kit.Box(p.Ice, new Vector3(0f, 0.71f, 0f), new Vector3(2.02f, 0.05f, 0.86f));
            for (int i = 0; i < 6; i++)
                kit.Box(i % 2 == 0 ? p.White : p.Coral, new Vector3(-0.85f + i * 0.34f, 0.46f, -0.53f), new Vector3(0.34f, 0.28f, 0.04f));
            for (int x = -1; x <= 1; x += 2)
                kit.Beam(p.WoodDark, new Vector3(x * 1.05f, 0.6f, 0.52f), new Vector3(x * 1.05f, 1.45f, 0.52f), 0.1f);
            kit.Box(p.Cream, new Vector3(0f, 1.28f, 0.54f), new Vector3(2.2f, 0.42f, 0.08f));
            bool crab = kind == FishKind.Crab;
            bool squid = kind == FishKind.Squid;
            if (crab) CatchCrab(kit, p, new Vector3(0f, 1.6f, 0.52f), 1.7f);
            else if (squid) CatchSquid(kit, p, new Vector3(0.05f, 1.66f, 0.52f), 1.9f);
            else Fish(kit, p, new Vector3(0f, 1.28f, 0.44f), Quaternion.Euler(0f, 90f, 0f), 1.2f, skin);
            GameObject body = Part("Govde", root.transform, kit, default, true, meshName);

            // Biriken stok görünsün diye üç kat balık (veya yengeç, kalamar).
            var slots = new GameObject[36];
            for (int i = 0; i < slots.Length; i++)
            {
                int layer = i / 12;
                int column = i % 6;
                int row = i % 12 / 6;
                var at = new Vector3((column - 2.5f) * 0.33f + (layer % 2) * 0.09f, 0.8f + layer * 0.13f, (row - 0.5f) * -0.4f);
                slots[i] = Instance("TezgahBaligi" + i, body.transform, squid ? squidMesh : crab ? crabMesh : fishMesh, look, at);
                // Balık yan yatar, yengeç ve kalamar düz durur.
                slots[i].transform.localRotation = crab || squid
                    ? Quaternion.Euler(0f, (squid ? 90f : 180f) + (i * 53 % 70) - 35f, 0f)
                    : Quaternion.Euler(0f, (i * 53 % 34) - 17f, 82f);
                slots[i].transform.localScale = Vector3.one * (crab ? 0.72f : squid ? 0.62f : 0.85f);
                slots[i].SetActive(false);
            }

            Transform mouth = Empty("Agiz", root.transform, new Vector3(0f, 1.05f, 0f)).transform;
            Block(position.x - 0.5f, position.z + 0.05f, 0.6f);
            Block(position.x + 0.5f, position.z + 0.05f, 0.6f);
            return Stack(root, FishSource.Counter, kind, body.transform, mouth, slots);
        }

        private GameObject BuildDropZone(string name, FishKind kind, Vector3 position, HarborPlayer player, FishStack basket,
            FishStack counter)
        {
            var root = Empty(name, world, position);
            Transform ring = FloorRing(root.transform, position, 0.85f, p.Yellow, "DropRing");

            var zone = root.AddComponent<TransferZone>();
            Set(zone, "harbor", harbor);
            Set(zone, "player", player);
            Set(zone, "sounds", sounds);
            Set(zone, "radius", 1.3f);
            Set(zone, "effects", effects);
            Set(zone, "from", basket);
            Set(zone, "to", counter);
            Set(zone, "marker", ring);
            Set(zone, "kind", kind);
            return root;
        }

        private void CoinStack(MeshKit kit, Vector3 at, int coins)
        {
            for (int i = 0; i < coins; i++)
                kit.Cylinder(p.Gold, at + new Vector3(0f, i * 0.062f, 0f), 0.13f, 0.045f, 10, p.Straw);
        }

        private MoneyPile BuildMoney(string name, FishKind kind, Vector3 position, HarborPlayer player, Transform playerPocket,
            Transform cashierPocket)
        {
            var root = Empty(name, world, position);

            var mat = new MeshKit();
            mat.Cylinder(p.Green, Vector3.zero, 0.6f, 0.025f, 20);
            mat.Ring(p.Cream, new Vector3(0f, 0.032f, 0f), 0.5f, 0.6f, 20);
            GameObject marker = Part("Hali", root.transform, mat, default, false, "MoneyMat");

            var coinKit = new MeshKit();
            CoinStack(coinKit, Vector3.zero, 1);
            Mesh coinMesh = HarborAssets.Save("CoinFlat", coinKit.ToMesh("CoinFlat"));
            var coins = new GameObject[20];
            for (int i = 0; i < coins.Length; i++)
            {
                int pile = i % 5;
                int level = i / 5;
                float a = pile / 5f * Mathf.PI * 2f;
                var at = new Vector3(Mathf.Cos(a) * 0.27f, 0.035f + level * 0.062f, Mathf.Sin(a) * 0.27f);
                coins[i] = Instance("Para" + i, root.transform, coinMesh, coinKit.Materials, at);
                coins[i].SetActive(false);
            }

            RectTransform label = ui.WorldPanel("ParaEtiketi", root.transform, position + new Vector3(0f, 1.15f, 0f),
                new Vector2(200f, 60f), 0.8f, camera);
            ui.Image("Zemin", label, new Vector2(0.5f, 0.5f), Vector2.zero, label.sizeDelta, ui.Panel, HarborUi.Ink);
            var text = ui.Text("Metin", label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(184f, 52f), "0 Gold", 36f,
                HarborHud.GoldColor);
            HarborUi.Fit(text, 24f);
            label.gameObject.SetActive(false);


            var money = root.AddComponent<MoneyPile>();
            Set(money, "harbor", harbor);
            Set(money, "player", player);
            Set(money, "effects", effects);
            Set(money, "sounds", sounds);
            Set(money, "marker", marker.transform);
            Set(money, "coins", coins);
            Set(money, "label", label.gameObject);
            Set(money, "labelText", text);
            Set(money, "playerPocket", playerPocket);
            Set(money, "kind", kind);
            Set(money, "cashierPocket", cashierPocket);
            return money;
        }

        // ---------------------------------------------------------------- Çalışanlar

        private GameObject BuildCashier(string name, Vector3 position, float yaw, NpcLook look, out Transform pocket)
        {
            var root = Empty(name, world, position);
            var pivot = Empty("Model", root.transform);
            pivot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Character(pivot.transform, look, out _);
            pocket = Empty("Cep", root.transform, new Vector3(0f, 1f, 0f)).transform;
            root.SetActive(false);
            return root;
        }

        // ---------------------------------------------------------------- Tekneler

        private CustomerBoatDirector BuildCustomerBoat(string name, FishKind kind, Transform systems, FishStack counter,
            MoneyPile money, Vector3[] arrival, Vector3[] departure)
        {
            var root = Empty(name, world, arrival[arrival.Length - 1]);
            Transform hull = Empty("Govde", root.transform).transform;

            var shell = new MeshKit();
            shell.Hull(p.Coral, p.PlankA, CustomerHull);
            // Kabuğun rengi her ziyarette değişir; güverte ahşap kalır.
            GameObject paint = Part("Kabuk", hull, shell, default, true, "CustomerShell");

            var details = new MeshKit();
            CustomerDetails(details, p, (int)kind);
            Part("Ayrintilar", hull, details, default, true, "CustomerDetails" + (int)kind);

            Transform cargo = Empty("Yuk", hull, new Vector3(0f, 1.0f, 0.95f)).transform;
            ParticleSystem wake = Wake(root.transform, new Vector3(0f, 0.08f, -1.9f), 1.0f);

            var motion = root.AddComponent<BoatMotion>();
            Set(motion, "hull", hull);
            Set(motion, "wake", wake);

            var director = Empty(name + "Yonetimi", systems).AddComponent<CustomerBoatDirector>();
            Set(director, "kind", kind);
            boatMotions.Add(motion);
            Set(director, "harbor", harbor);
            Set(director, "effects", effects);
            Set(director, "sounds", sounds);
            Set(director, "counter", counter);
            Set(director, "money", money);
            Set(director, "boat", motion);
            Set(director, "cargo", cargo);
            Set(director, "hullRenderer", paint.GetComponent<MeshRenderer>());
            Set(director, "hullColors", new[] { p.Coral, p.Yellow, p.Green, p.Pink, p.Blue });
            Set(director, "arrivalPath", arrival);
            Set(director, "departurePath", departure);
            Set(director, "dockHeading", Vector3.forward);
            root.SetActive(false);
            return director;
        }

        /// <summary>
        /// Sardalya teknesi veya yeşil şeritli Levrek Teknesi. İkisinde de ağ ve motor yükseltmesinin parçaları
        /// kapalı durur; Levrek Teknesi'nin ağ mantarları sarıdır.
        /// </summary>
        private AutoFishingBoat BuildAutoBoat(string name, FishKind kind, Vector3 dock, Vector3 heading, Transform systems,
            FishStack counter, Vector3[] delivery, Vector3[] outward, Vector3[] homeward, out GameObject netParts,
            out GameObject engineParts)
        {
            bool bass = kind == FishKind.Bass;
            var root = Empty(name, world, dock);
            root.transform.rotation = Quaternion.LookRotation(heading);
            Transform hull = Empty("Govde", root.transform).transform;

            var body = new MeshKit();
            FishingBoat(body, p);
            if (bass) Rim(body, p.Green, FishingHull, 0f, 0.15f, 0.56f);
            Part("TekneGovdesi", hull, body, default, true, bass ? "BassBoat" : "FishingBoat");

            Transform boom = Empty("Bom", hull, new Vector3(0f, 2.45f, 0.05f)).transform;
            var arm = new MeshKit();
            arm.Beam(p.Orange, Vector3.zero, new Vector3(0f, 0.05f, 1.85f), 0.13f);
            arm.Beam(p.Metal, new Vector3(0f, 0.35f, 0f), new Vector3(0f, 0.08f, 1.75f), 0.04f);
            arm.Ball(p.Metal, new Vector3(0f, 0f, 1.85f), Vector3.one * 0.12f);
            Part("BomKolu", boom, arm, default, true, "Boom");

            var mesh = new MeshKit();
            HangingNet(mesh, p);
            Transform net = Part("Ag", boom, mesh, new Vector3(0f, 0f, 1.85f), true, "HangingNet").transform;
            Transform splash = Empty("AgSicrama", boom, new Vector3(0f, -2.4f, 1.85f)).transform;
            Transform cargo = Empty("Yuk", hull, new Vector3(0f, 1.1f, 1.05f)).transform;

            // Büyük ağ: küpeştede mantarlar ve köşkün üstünde yedek ağ.
            Material cork = bass ? p.Yellow : p.Orange;
            var floats = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 5; i++)
                floats.Ball(cork, new Vector3(s * 1.14f, 0.88f, -0.55f + i * 0.42f), Vector3.one * 0.17f);
            floats.Ball(p.Net, new Vector3(0f, 2.22f, -1.2f), new Vector3(0.62f, 0.27f, 0.5f), 0.18f, 4);
            for (int i = 0; i < 3; i++)
                floats.Ball(cork, new Vector3(-0.35f + i * 0.35f, 2.46f, -1.15f + (i % 2) * 0.18f), Vector3.one * 0.14f);
            netParts = Part("TekneAgi", hull, floats, default, true, bass ? "BassBoatNetParts" : "BoatNetParts");
            netParts.SetActive(false);

            // Güçlü motor: kıçta iki motor ve gövdede sarı hız şeridi (Levrek Teknesi'nde yeşil şeridin üstünde).
            var motors = new MeshKit();
            OutboardMotor(motors, new Vector3(-0.45f, 0.82f, -2.42f));
            OutboardMotor(motors, new Vector3(0.45f, 0.82f, -2.42f));
            Rim(motors, p.Yellow, FishingHull, 0f, bass ? 0.1f : 0.15f, bass ? 0.34f : 0.56f);
            engineParts = Part("TekneMotoru", hull, motors, default, true, bass ? "BassBoatEngineParts" : "BoatEngineParts");
            engineParts.SetActive(false);

            HarborConfig config = harbor.Config;
            var deck = new GameObject[bass
                ? Mathf.Max(config.bassBoatCatch, config.bigBassBoatCatch)
                : Mathf.Max(config.boatCatch, config.bigBoatCatch)];
            for (int i = 0; i < deck.Length; i++)
            {
                var at = new Vector3((i % 4 - 1.5f) * 0.25f, 0.95f + (i / 4) * 0.13f, 1.05f + (i / 4) * 0.06f);
                deck[i] = Instance("GuverteBaligi" + i, hull, fishMesh, bass ? bassMaterials : fishMaterials, at);
                deck[i].transform.localRotation = Quaternion.Euler(0f, i * 53f, 75f);
                deck[i].SetActive(false);
            }

            ParticleSystem wake = Wake(root.transform, new Vector3(0f, 0.08f, -2.4f), 1.4f);
            var motion = root.AddComponent<BoatMotion>();
            Set(motion, "hull", hull);
            Set(motion, "wake", wake);

            boatMotions.Add(motion);

            var auto = Empty(name + "Yonetimi", systems).AddComponent<AutoFishingBoat>();
            Set(auto, "kind", kind);
            Set(auto, "harbor", harbor);
            Set(auto, "effects", effects);
            Set(auto, "sounds", sounds);
            Set(auto, "counter", counter);
            Set(auto, "boat", motion);
            Set(auto, "boom", boom);
            Set(auto, "net", net);
            Set(auto, "netSplashPoint", splash);
            Set(auto, "cargo", cargo);
            Set(auto, "deckFish", deck);
            Set(auto, "deliveryPath", delivery);
            Set(auto, "outPath", outward);
            Set(auto, "returnPath", homeward);
            Set(auto, "dockHeading", heading);

            if (!bass)
            {
                // Bağlama kazıkları limanda hep durur.
                var posts = new MeshKit();
                foreach (float x in new[] { -0.15f, 1.5f })
                {
                    posts.Cylinder(p.Navy, new Vector3(x, DeckY, 3.08f), 0.11f, 0.3f, 8, p.Orange);
                    Block(x, 3.08f, 0.11f);
                }

                Part("TekneBabalari", world, posts, default, true, "BoatBollards");
            }

            root.SetActive(false);
            return auto;
        }

        // ---------------------------------------------------------------- Satın alma noktaları

        private Transform[] BuildPads(HarborPlayer player)
        {
            return new[]
            {
                BuildPad(player, UpgradeId.Basket, new Vector3(-0.5f, DeckY, -0.45f), "Big Basket",
                    "Carry more fish"),
                BuildPad(player, UpgradeId.Net, new Vector3(-0.5f, DeckY, -0.45f), "Advanced\nFishing Net", "Catch fish faster"),
                BuildPad(player, UpgradeId.Boots, new Vector3(-0.5f, DeckY, -0.45f), "Speed Boots", "Walk faster"),
                BuildPad(player, UpgradeId.Cashier, new Vector3(-0.5f, DeckY, -0.45f), "Cashier", "Collects your money"),
                BuildPad(player, UpgradeId.Boat, BoatPadPosition, "Auto\nFishing Boat", "Brings fish to the stall"),
                BuildPad(player, UpgradeId.BoatNet, BoatPadPosition, "Bigger\nBoat Net",
                    "Hauls in more fish"),
                BuildPad(player, UpgradeId.BoatEngine, BoatPadPosition, "Powerful\nEngine", "Shorter boat trips"),
                BuildPad(player, UpgradeId.LevrekPier, new Vector3(-3.1f, DeckY, -0.45f), "Sea Bass Cove", "New fish, new buyers"),
                BuildPad(player, UpgradeId.BassRod, BassPadPosition, "Double Rod",
                    "Catch sea bass faster"),
                BuildPad(player, UpgradeId.BassBait, BassPadPosition, "Bait Bucket",
                    "Fish stay longer"),
                BuildPad(player, UpgradeId.BassCashier, BassPadPosition, "Sea Bass\nCashier", "Collects bass money"),
                BuildPad(player, UpgradeId.GoldenBass, BassPadPosition, "Golden Bass", "Catch the shining fish"),
                BuildPad(player, UpgradeId.BassBoat, BassPadPosition, "Sea Bass\nBoat", "Brings bass to the stall"),
                BuildPad(player, UpgradeId.BassBoatNet, BassPadPosition, "Bigger\nBass Net", "Hauls in more bass"),
                BuildPad(player, UpgradeId.BassBoatEngine, BassPadPosition, "Powerful\nBass Engine", "Faster bass trips"),
                BuildPad(player, UpgradeId.CrabCove, CrabCovePadPosition, "Crab Cove", "Traps, crabs, new buyers"),
                BuildPad(player, UpgradeId.MoreTraps, CrabPadPosition, "More Traps", "Two extra traps"),
                BuildPad(player, UpgradeId.TastyBait, CrabPadPosition, "Tasty Bait", "Traps fill faster"),
                BuildPad(player, UpgradeId.PackBasket, CrabPadPosition, "Pack Basket", "Carry even more"),
                BuildPad(player, UpgradeId.BiggerTraps, CrabPadPosition, "Bigger\nTraps", "More crabs per haul"),
                BuildPad(player, UpgradeId.CrabCashier, CrabPadPosition, "Crab\nCashier", "Collects crab money"),
                BuildPad(player, UpgradeId.CrabHelper, CrabPadPosition, "Crab\nHelper", "Works the traps"),
                BuildPad(player, UpgradeId.HelperCrate, CrabPadPosition, "Bigger\nCrate", "More crabs per trip"),
                BuildPad(player, UpgradeId.QuickHelper, CrabPadPosition, "Quick\nHelper", "Helper works faster"),
                BuildPad(player, UpgradeId.SquidWaters, SquidWatersPadPosition, "Squid Waters", "A boat of your own"),
                BuildPad(player, UpgradeId.BiggerHold, SquidPadPosition, "Bigger Hold", "Carry more squid"),
                BuildPad(player, UpgradeId.FasterOars, SquidPadPosition, "Faster Oars", "Row faster"),
                BuildPad(player, UpgradeId.BrightLantern, SquidPadPosition, "Bright\nLantern", "Scoop squid faster"),
                BuildPad(player, UpgradeId.SquidCashier, SquidPadPosition, "Squid\nCashier", "Collects squid money"),
                BuildPad(player, UpgradeId.Deckhand, SquidPadPosition, "Deckhand", "A second boat fishes"),
                BuildPad(player, UpgradeId.DeckhandNet, SquidPadPosition, "Deckhand's\nNet", "Brings back more squid"),
                BuildPad(player, UpgradeId.DeckhandMotor, SquidPadPosition, "Outboard\nMotor", "Deckhand moves faster"),
                BuildPad(player, UpgradeId.SeasideRestaurant, RestaurantPadPosition, "Seaside\nRestaurant", "Cook for your guests"),
                BuildPad(player, UpgradeId.Chef, DiningPadPosition, "Chef", "Cooks for you"),
                BuildPad(player, UpgradeId.MoreTables, DiningPadPosition, "More Tables", "Seat more guests"),
                BuildPad(player, UpgradeId.TerraceLights, DiningPadPosition, "Terrace\nLights", "Guests visit more often"),
                BuildPad(player, UpgradeId.RestaurantCashier, DiningPadPosition, "Restaurant\nCashier", "Collects the bills"),
                BuildPad(player, UpgradeId.Waiter, DiningPadPosition, "Waiter", "Serves the plates"),
                BuildPad(player, UpgradeId.VipGuests, DiningPadPosition, "VIP\nGuests", "Rich guests pay big"),
                BuildPad(player, UpgradeId.WaiterTray, DiningPadPosition, "Bigger Tray", "Waiter carries two"),
                BuildPad(player, UpgradeId.QuickWaiter, DiningPadPosition, "Quick Waiter", "Serves faster"),
                BuildPad(player, UpgradeId.Shipyard, ShipyardPadPosition, "Shipyard", "Build a steamer"),
                BuildPad(player, UpgradeId.ShipHull, SteamerPadPosition, "Steamer\nHull", "Your ship takes shape"),
                BuildPad(player, UpgradeId.ShipCabin, SteamerPadPosition, "Steamer\nCabin", "A cabin and a bridge"),
                BuildPad(player, UpgradeId.ShipFunnel, SteamerPadPosition, "Steamer\nFunnel", "Smoke and lights")
            };
        }

        private void OutboardMotor(MeshKit kit, Vector3 head)
        {
            kit.Box(p.Red, head, new Vector3(0.4f, 0.42f, 0.46f));
            kit.Box(p.RockDark, head + new Vector3(0f, 0.26f, 0f), new Vector3(0.34f, 0.12f, 0.4f));
            kit.Box(p.Yellow, head + new Vector3(0f, 0.03f, -0.24f), new Vector3(0.3f, 0.09f, 0.03f));
            kit.Beam(p.Metal, head + new Vector3(0f, -0.2f, 0f), head + new Vector3(0f, -0.72f, -0.05f), 0.12f);
            kit.Box(p.Gold, head + new Vector3(0f, -0.7f, -0.17f), new Vector3(0.36f, 0.08f, 0.05f));
            kit.Box(p.Gold, head + new Vector3(0f, -0.7f, -0.17f), new Vector3(0.08f, 0.36f, 0.05f));
        }

        /// <summary>Hız çizgili bir çift ayakkabı.</summary>
        private void SpeedShoes(MeshKit kit, Material leather, Material streak)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var sole = new Vector3(0.12f, 0f, s * 0.19f);
                kit.Box(p.White, sole + new Vector3(0f, 0.04f, 0f), new Vector3(0.56f, 0.08f, 0.26f));
                kit.Box(leather, sole + new Vector3(0.02f, 0.18f, 0f), new Vector3(0.5f, 0.2f, 0.24f));
                kit.Box(leather, sole + new Vector3(-0.13f, 0.34f, 0f), new Vector3(0.2f, 0.14f, 0.23f));
                for (int i = 0; i < 3; i++)
                    kit.Box(streak, sole + new Vector3(-0.5f - i * 0.04f, 0.1f + i * 0.14f, 0f),
                        new Vector3(0.26f - i * 0.04f, 0.045f, 0.06f));
            }
        }

        private void PadSample(MeshKit kit, UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Basket:
                    BasketMesh(kit, 0.24f, 0.36f, 0.5f);
                    break;

                case UpgradeId.BoatNet:
                case UpgradeId.BassBoatNet:
                    HangingNet(kit, p);
                    break;

                case UpgradeId.BoatEngine:
                case UpgradeId.BassBoatEngine:
                    OutboardMotor(kit, Vector3.zero);
                    break;

                case UpgradeId.Net:
                case UpgradeId.DeckhandNet:
                    if (id == UpgradeId.DeckhandNet) CatchSquid(kit, p, new Vector3(0.02f, 0.38f, -0.14f), 1.1f);
                    const int sides = 10;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i / (float)sides * Mathf.PI * 2f;
                        float b = (i + 1) / (float)sides * Mathf.PI * 2f;
                        kit.Beam(p.Teal, new Vector3(Mathf.Cos(a) * 0.38f, 0.35f + Mathf.Sin(a) * 0.38f, 0f),
                            new Vector3(Mathf.Cos(b) * 0.38f, 0.35f + Mathf.Sin(b) * 0.38f, 0f), 0.08f);
                    }

                    NetGrid(kit, p.Net, new Vector3(-0.27f, 0.62f, 0f), new Vector3(0.54f, 0f, 0f), new Vector3(0f, -0.54f, 0f), 4, 4, 0f);
                    kit.Beam(p.Straw, new Vector3(0f, -0.03f, 0f), new Vector3(0f, -0.36f, 0f), 0.1f);
                    break;

                case UpgradeId.Boots:
                    // Bir çift kırmızı çizme.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var heel = new Vector3(s * 0.2f, 0f, s * -0.05f);
                        kit.Box(p.RockDark, heel + new Vector3(0f, 0.035f, 0.09f), new Vector3(0.27f, 0.07f, 0.5f));
                        kit.Box(p.Red, heel + new Vector3(0f, 0.15f, 0.12f), new Vector3(0.25f, 0.18f, 0.42f));
                        kit.Frustum(p.Red, heel + new Vector3(0f, 0.2f, -0.03f), 0.13f, 0.15f, 0.42f, 8, Quaternion.identity);
                        kit.Cylinder(p.Gold, heel + new Vector3(0f, 0.6f, -0.03f), 0.17f, 0.07f, 8);
                    }

                    break;

                case UpgradeId.GoldenBass:
                    Fish(kit, p, new Vector3(0f, 0.34f, 0f), Quaternion.Euler(-24f, 90f, 0f), 1.8f, p.Gold);
                    for (int i = 0; i < 3; i++)
                        kit.Ball(p.Gold, new Vector3(-0.4f + i * 0.4f, 0.74f + (i % 2) * 0.14f, 0f), Vector3.one * 0.08f);
                    break;

                case UpgradeId.CrabCove:
                    for (int i = 0; i < 4; i++)
                        kit.Box(i % 2 == 0 ? p.PlankA : p.PlankC, new Vector3(-0.33f + i * 0.22f, 0f, 0f), new Vector3(0.2f, 0.09f, 0.75f));
                    CatchCrab(kit, p, new Vector3(0f, 0.28f, 0f), 1.8f);
                    break;

                case UpgradeId.MoreTraps:
                    CrabCage(kit, p, new Vector3(-0.3f, 0f, 0.05f), 0.75f);
                    CrabCage(kit, p, new Vector3(0.3f, 0f, -0.05f), 0.75f);
                    break;

                case UpgradeId.TastyBait:
                    kit.Frustum(p.Metal, Vector3.zero, 0.2f, 0.28f, 0.42f, 9, Quaternion.identity, p.RockDark);
                    Fish(kit, p, new Vector3(0f, 0.5f, 0f), Quaternion.Euler(-35f, 90f, 0f), 1f);
                    Fish(kit, p, new Vector3(0.1f, 0.46f, 0.08f), Quaternion.Euler(-20f, 20f, 0f), 0.8f);
                    break;

                case UpgradeId.BiggerTraps:
                    CrabCage(kit, p, Vector3.zero, 1.3f);
                    CatchCrab(kit, p, new Vector3(0f, 0.2f, 0f), 1.1f);
                    break;

                case UpgradeId.CrabHelper:
                    CrabCage(kit, p, Vector3.zero, 0.9f);
                    kit.Cylinder(p.Yellow, new Vector3(0f, 0.55f, 0f), 0.36f, 0.05f, 12);
                    kit.Frustum(p.Yellow, new Vector3(0f, 0.6f, 0f), 0.25f, 0.14f, 0.22f, 12, Quaternion.identity);
                    break;

                case UpgradeId.SquidWaters:
                    CatchSquid(kit, p, new Vector3(0f, 0.34f, 0f), 1.9f);
                    for (int i = 0; i < 4; i++)
                        kit.Box(i % 2 == 0 ? p.PlankA : p.PlankC, new Vector3(-0.33f + i * 0.22f, 0f, 0f), new Vector3(0.2f, 0.09f, 0.75f));
                    break;

                case UpgradeId.BiggerHold:
                    Crate(kit, p, new Vector3(-0.18f, 0f, 0f), 0.46f, 14f);
                    Crate(kit, p, new Vector3(0.26f, 0f, 0.06f), 0.34f, -18f);
                    CatchSquid(kit, p, new Vector3(-0.14f, 0.55f, 0f), 0.9f);
                    break;

                case UpgradeId.FasterOars:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        kit.Beam(p.PlankA, new Vector3(s * 0.34f, 0f, 0f), new Vector3(-s * 0.28f, 0.72f, 0f), 0.08f);
                        kit.Box(p.Red, new Vector3(s * 0.4f, -0.07f, 0f), new Vector3(0.2f, 0.34f, 0.06f), Quaternion.Euler(0f, 0f, s * 40f));
                    }

                    break;

                case UpgradeId.BrightLantern:
                    kit.Box(p.WoodDark, new Vector3(0f, 0.03f, 0f), new Vector3(0.5f, 0.08f, 0.5f));
                    kit.Box(p.Glow, new Vector3(0f, 0.34f, 0f), new Vector3(0.32f, 0.5f, 0.32f));
                    kit.Frustum(p.Teal, new Vector3(0f, 0.62f, 0f), 0.36f, 0.03f, 0.24f, 6, Quaternion.identity);
                    break;

                case UpgradeId.Deckhand:
                    RowboatMesh(kit, p.Coral, p.White);
                    break;

                case UpgradeId.SeasideRestaurant:
                    DishMesh(kit, 0, new Vector3(0f, 0.1f, 0f), 1.5f);
                    kit.Beam(p.Coral, new Vector3(-0.5f, 0.55f, 0f), new Vector3(0f, 0.86f, 0f), 0.1f);
                    kit.Beam(p.Coral, new Vector3(0.5f, 0.55f, 0f), new Vector3(0f, 0.86f, 0f), 0.1f);
                    break;

                case UpgradeId.MoreTables:
                    kit.Cylinder(p.WoodDark, Vector3.zero, 0.07f, 0.4f, 8);
                    kit.Cylinder(p.White, new Vector3(0f, 0.4f, 0f), 0.38f, 0.07f, 14, p.Cream);
                    kit.Cylinder(p.PlankC, new Vector3(0.55f, 0f, 0f), 0.15f, 0.2f, 8, p.PlankA);
                    kit.Cylinder(p.PlankC, new Vector3(-0.55f, 0f, 0f), 0.15f, 0.2f, 8, p.PlankA);
                    break;

                case UpgradeId.Chef:
                    kit.Cylinder(p.White, Vector3.zero, 0.27f, 0.34f, 12);
                    kit.Ball(p.White, new Vector3(0f, 0.45f, 0f), new Vector3(0.38f, 0.22f, 0.38f));
                    break;

                case UpgradeId.Waiter:
                    kit.Beam(p.Navy, new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.32f, 0f), 0.09f);
                    DishMesh(kit, 1, new Vector3(0f, 0.34f, 0f), 1.4f);
                    break;

                case UpgradeId.VipGuests:
                    // Altın tokalı evrak çantası ve üstünde altın top.
                    kit.Box(p.Navy, new Vector3(0f, 0.14f, 0f), new Vector3(0.64f, 0.38f, 0.22f));
                    kit.Box(p.Gold, new Vector3(0f, 0.16f, -0.12f), new Vector3(0.14f, 0.1f, 0.03f));
                    kit.Beam(p.Gold, new Vector3(-0.1f, 0.36f, 0f), new Vector3(0.1f, 0.36f, 0f), 0.05f);
                    kit.Ball(p.Gold, new Vector3(0f, 0.68f, 0f), new Vector3(0.22f, 0.22f, 0.22f));
                    break;

                case UpgradeId.WaiterTray:
                    kit.Box(p.Navy, new Vector3(0f, 0.12f, 0f), new Vector3(1.04f, 0.07f, 0.5f));
                    DishMesh(kit, 1, new Vector3(-0.26f, 0.18f, 0f), 0.95f);
                    DishMesh(kit, 2, new Vector3(0.26f, 0.18f, 0f), 0.95f);
                    break;

                case UpgradeId.QuickWaiter:
                    SpeedShoes(kit, p.Blue, p.Yellow);
                    break;

                case UpgradeId.QuickHelper:
                    SpeedShoes(kit, p.Yellow, p.White);
                    break;

                case UpgradeId.PackBasket:
                    PackBasketMesh(kit, 0.62f);
                    break;

                case UpgradeId.HelperCrate:
                    Crate(kit, p, Vector3.zero, 0.56f, 12f);
                    CatchCrab(kit, p, new Vector3(-0.12f, 0.66f, 0f), 1f);
                    CatchCrab(kit, p, new Vector3(0.16f, 0.62f, 0.08f), 0.9f);
                    break;

                case UpgradeId.DeckhandMotor:
                    OutboardMotor(kit, Vector3.zero);
                    break;

                case UpgradeId.TerraceLights:
                    kit.Beam(p.WoodDark, new Vector3(-0.45f, 0.62f, 0f), new Vector3(0.45f, 0.62f, 0f), 0.04f);
                    for (int i = 0; i < 4; i++)
                        kit.Ball(i % 2 == 0 ? p.Yellow : p.Pink, new Vector3(-0.36f + i * 0.24f, 0.48f, 0f), new Vector3(0.09f, 0.12f, 0.09f));
                    kit.Box(p.PlankB, new Vector3(0f, 0.08f, 0f), new Vector3(0.55f, 0.18f, 0.24f));
                    for (int i = 0; i < 4; i++) kit.Ball(p.Green, new Vector3(-0.2f + i * 0.13f, 0.24f, 0f), Vector3.one * 0.09f);
                    break;

                case UpgradeId.Cashier:
                case UpgradeId.BassCashier:
                case UpgradeId.CrabCashier:
                case UpgradeId.SquidCashier:
                case UpgradeId.RestaurantCashier:
                    CoinStack(kit, new Vector3(-0.22f, 0f, 0f), 5);
                    CoinStack(kit, new Vector3(0.12f, 0f, 0.1f), 8);
                    CoinStack(kit, new Vector3(0.22f, 0f, -0.18f), 3);
                    break;

                case UpgradeId.Boat:
                case UpgradeId.BassBoat:
                    FishingBoat(kit, p);
                    break;

                case UpgradeId.BassRod:
                    // İki uçlu olta ve altın makara.
                    kit.Beam(p.WoodDark, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.38f, 0f), 0.1f);
                    kit.Beam(p.Teal, new Vector3(0f, 0.38f, 0f), new Vector3(-0.16f, 0.95f, 0f), 0.06f);
                    kit.Beam(p.Orange, new Vector3(0f, 0.38f, 0f), new Vector3(0.2f, 0.9f, 0f), 0.06f);
                    kit.Ball(p.Gold, new Vector3(0.1f, 0.14f, 0f), Vector3.one * 0.12f);
                    kit.Ball(p.Red, new Vector3(-0.16f, 0.99f, 0f), Vector3.one * 0.06f);
                    kit.Ball(p.Levrek, new Vector3(0.2f, 0.94f, 0f), Vector3.one * 0.07f);
                    break;

                case UpgradeId.BassBait:
                    kit.Frustum(p.Metal, Vector3.zero, 0.2f, 0.28f, 0.42f, 9, Quaternion.identity, p.RockDark);
                    Fish(kit, p, new Vector3(0f, 0.5f, 0f), Quaternion.Euler(-35f, 90f, 0f), 1f, p.Levrek);
                    Fish(kit, p, new Vector3(0.1f, 0.46f, 0.08f), Quaternion.Euler(-20f, 20f, 0f), 0.8f, p.Levrek);
                    break;

                case UpgradeId.Shipyard:
                    ShipyardSample(kit);
                    break;

                case UpgradeId.ShipHull:
                    SteamerHull(() => kit);
                    break;

                case UpgradeId.ShipCabin:
                    SteamerCabin(() => kit);
                    break;

                case UpgradeId.ShipFunnel:
                    SteamerFunnel(() => kit);
                    break;

                case UpgradeId.LevrekPier:
                    for (int i = 0; i < 4; i++)
                        kit.Box(i % 2 == 0 ? p.PlankA : p.PlankC, new Vector3(-0.33f + i * 0.22f, 0f, 0f), new Vector3(0.2f, 0.09f, 0.75f));
                    Fish(kit, p, new Vector3(0f, 0.38f, 0f), Quaternion.Euler(-20f, 90f, 0f), 1.4f, p.Levrek);
                    break;
            }
        }

        private Transform BuildPad(HarborPlayer player, UpgradeId id, Vector3 position, string title, string hint)
        {
            var root = Empty("Nokta_" + id, world, position);
            Transform visual = Empty("Gorunum", root.transform).transform;

            var trim = new MeshKit();
            trim.Ring(p.Cream, Vector3.zero, 0.82f, 0.94f, 24);
            Part("Cerceve", visual, trim, new Vector3(0f, 0.012f, 0f), false, "PadTrim");

            var disc = new MeshKit();
            disc.Cylinder(p.PadIdle, Vector3.zero, 0.8f, 0.03f, 24);
            var pad = Part("Disk", visual, disc, default, false, "PadDisc").GetComponent<MeshRenderer>();

            Transform preview = Empty("Ornek", visual, new Vector3(0f, 0.55f, 0f)).transform;
            var sample = new MeshKit();
            PadSample(sample, id);
            GameObject model = Part("Model", preview, sample, default, true, "PadSample" + id);
            if (id == UpgradeId.Boat || id == UpgradeId.BassBoat)
            {
                model.transform.localScale = Vector3.one * 0.28f;
                model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
            else if (id == UpgradeId.Deckhand)
            {
                model.transform.localScale = Vector3.one * 0.45f;
                model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                model.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            }
            else if (id == UpgradeId.BoatNet || id == UpgradeId.BassBoatNet)
            {
                // Ağ yukarıdan sarkacak biçimde modellendi; noktanın üstünde dursun.
                model.transform.localScale = new Vector3(0.6f, 0.32f, 0.6f);
                model.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            }
            else if (id == UpgradeId.BoatEngine || id == UpgradeId.BassBoatEngine || id == UpgradeId.DeckhandMotor)
            {
                model.transform.localScale = Vector3.one * 0.8f;
                model.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            }
            else if (id == UpgradeId.ShipHull)
            {
                model.transform.localScale = Vector3.one * 0.13f;
                model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                model.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            }
            else if (id == UpgradeId.ShipCabin)
            {
                // Gemi parçaları gemideki yerleriyle modellendi; noktanın ortasına çekilir.
                model.transform.localScale = Vector3.one * 0.3f;
                model.transform.localPosition = new Vector3(0f, -0.27f, 0.5f);
            }
            else if (id == UpgradeId.ShipFunnel)
            {
                model.transform.localScale = Vector3.one * 0.36f;
                model.transform.localPosition = new Vector3(0f, -0.8f, 0.9f);
            }
            else if (id != UpgradeId.Net && id != UpgradeId.DeckhandNet)
            {
                model.transform.localScale = Vector3.one * 0.8f;
            }

            RectTransform label = ui.WorldPanel("Etiket", visual, position + new Vector3(0f, 2.65f, 0.1f),
                new Vector2(330f, 196f), 0.82f, camera);
            ui.Image("Zemin", label, new Vector2(0.5f, 0.5f), Vector2.zero, label.sizeDelta, ui.Panel, HarborUi.Ink);
            var name = ui.Text("Ad", label, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(310f, 82f), title, 34f, Color.white);
            name.textWrappingMode = TextWrappingModes.Normal;
            name.lineSpacing = -12f;
            HarborUi.Fit(name, 22f);
            var effect = ui.Text("Etki", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(310f, 40f), hint, 34f,
                HarborHud.FishColor);
            HarborUi.Fit(effect, 18f);
            var price = ui.Text("Fiyat", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -51f), new Vector2(310f, 44f),
                GoldText.Short(harbor.PriceOf(id)) + " Gold", 36f, HarborHud.GoldColor);
            HarborUi.Fit(price, 22f);
            Sprite square = HarborAssets.Icon("ui_square", 8, _ => Color.white);
            ui.Image("Cubuk", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -83f), new Vector2(290f, 12f), square, new Color(1f, 1f, 1f, 0.16f));
            Image fill = ui.Image("Dolum", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -83f), new Vector2(290f, 12f), square, HarborHud.GoldColor);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;

            var component = root.AddComponent<UpgradePad>();
            Set(component, "harbor", harbor);
            Set(component, "player", player);
            Set(component, "effects", effects);
            Set(component, "upgrade", id);
            Set(component, "title", title.Replace("\n", " "));
            Set(component, "visual", visual);
            Set(component, "pad", pad);
            Set(component, "idleMaterial", p.PadIdle);
            Set(component, "readyMaterial", p.PadReady);
            Set(component, "priceText", price);
            Set(component, "holdFill", fill);
            Set(component, "preview", preview);
            visual.gameObject.SetActive(false);
            return root.transform;
        }

        private GuideArrow BuildArrow(Transform player)
        {
            var root = Empty("HedefOku", world);
            var kit = new MeshKit();
            kit.Frustum(p.Arrow, Vector3.zero, 0.001f, 0.42f, 0.46f, 4, Quaternion.identity, p.ArrowShade);
            kit.Box(p.ArrowShade, new Vector3(0f, 0.68f, 0f), new Vector3(0.22f, 0.45f, 0.22f), Quaternion.Euler(0f, 45f, 0f));
            GameObject visual = Part("Ok", root.transform, kit, default, false, "GuideArrow");
            visual.SetActive(false);

            var arrow = root.AddComponent<GuideArrow>();
            Set(arrow, "visual", visual.transform);
            Set(arrow, "player", player);
            Set(arrow, "hideDistance", 1.4f);
            Set(arrow, "height", 0f);
            return arrow;
        }
    }
}

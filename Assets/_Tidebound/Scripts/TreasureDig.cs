using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Ufuk adasındaki gömülü hazine. Oyuncu kırmızı X'in yanındaki küreği alır, X'in üstünde E'ye art arda basarak kazar.
    /// Her basışta bir kürek vuruşu olur: kürek kalkar, çukura saplanır, toprağı kaldırıp yana fırlatır; fırlatılan
    /// topraklar yığına düşer, çukur büyür ve sandık biraz daha yükselir. Son vuruşta kapak açılır, altın hesaba geçer.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class TreasureDig : MonoBehaviour
    {
        private const int Hits = 8;
        private const float PickReach = 1.6f;
        private const float DigReach = 1.3f;
        private const float StandDistance = 0.7f;
        private const float GripFromTip = 0.8f;
        private static readonly Vector3 ShovelScale = new Vector3(1.3f, 0.9f, 1.3f);
        private const float RiseSpeed = 1.7f;
        private const float BuriedDepth = 1.15f;
        // Bir kürek vuruşunun süresi ve içindeki an noktaları (0-1).
        private const float StrokeSeconds = 0.78f;
        private const float StabAt = 0.46f;
        private const float ThrowAt = 0.7f;
        private const float ThrowEnd = 0.84f;
        private const float Gravity = 12f;
        private const int ClodCount = 48;

        private enum State
        {
            Shovel,
            Dig,
            Open,
            Done
        }

        private sealed class Clod
        {
            public Transform node;
            public Vector3 velocity;
            public float rest;
            public Vector3 spin;
            public bool active;
        }

        private struct Grip
        {
            public Vector3 hand;
            public float yaw;
            public float pitch;
            public float left;

            public static Grip Lerp(Grip a, Grip b, float t) => new Grip
            {
                hand = Vector3.Lerp(a.hand, b.hand, t),
                yaw = Mathf.Lerp(a.yaw, b.yaw, t),
                pitch = Mathf.Lerp(a.pitch, b.pitch, t),
                left = Mathf.Lerp(a.left, b.left, t)
            };
        }

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private GameObject mark;
        [SerializeField] private Transform pit;
        [SerializeField] private Transform mounds;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform lid;
        [SerializeField] private Transform shovelOnGround;
        [SerializeField] private Transform shovelHeld;
        [Tooltip("Kürek işi bitince burada, toprağa saplı kalır.")]
        [SerializeField] private Transform shovelDone;
        [Header("Kollar")]
        [SerializeField] private Transform upperArmRight;
        [SerializeField] private Transform lowerArmRight;
        [SerializeField] private Transform handRight;
        [SerializeField] private Transform upperArmLeft;
        [SerializeField] private Transform lowerArmLeft;
        [SerializeField] private Transform handLeft;
        [Header("Hedefler")]
        [SerializeField] private Transform shovelTarget;
        [SerializeField] private Transform digTarget;
        [SerializeField] private GameObject prompt;
        [SerializeField] private Image fill;
        [SerializeField] private RectTransform keyCap;
        [Header("Fırlatılan toprak")]
        [SerializeField] private Mesh clodMesh;
        [SerializeField] private Material[] clodMaterials = new Material[0];


        private State state;
        private int hits;
        private float punch;
        private float openTime;
        private float chestY;
        private Vector3 chestRest;
        private bool found;
        private float stroke = -1f;
        private bool queued;
        private bool stabbed;
        private int throwBudget;
        private bool thrown;
        private float throwAccumulator;
        private int side = 1;
        private bool atPit;
        private float gripWeight;
        private Grip grip = CarryGrip;
        private readonly List<Clod> clods = new List<Clod>();

        /// <summary>Hazine bulundu ve altın verildi (kayıt için).</summary>
        public event Action Finished;

        public bool Found => found;
        public bool Digging => state == State.Dig;
        public Transform Target => state == State.Shovel ? shovelTarget : digTarget;

        public string Hint => state == State.Shovel
            ? "Pick up the shovel lying next to the red X"
            : "Stand on the red X and press E again and again to dig";

        private void Awake()
        {
            chestRest = chest.localPosition;
            chest.gameObject.SetActive(false);
            pit.gameObject.SetActive(false);
            mounds.gameObject.SetActive(false);
            shovelHeld.gameObject.SetActive(false);
            prompt.SetActive(false);

            for (int i = 0; i < ClodCount; i++)
            {
                var go = new GameObject("Toprak" + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = clodMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = clodMaterials[i % clodMaterials.Length];
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                clods.Add(new Clod { node = go.transform });
            }
        }

        /// <summary>Kayıttan: hazine zaten bulunmuş, sandık açık, kürek toprakta.</summary>
        public void Restore()
        {
            found = true;
            hits = Hits;
            state = State.Done;
            mark.SetActive(false);
            shovelOnGround.gameObject.SetActive(false);
            pit.gameObject.SetActive(true);
            mounds.gameObject.SetActive(true);
            pit.localScale = Vector3.one;
            mounds.localScale = Vector3.one;
            chest.gameObject.SetActive(true);
            chest.localPosition = chestRest;
            lid.localRotation = Quaternion.Euler(110f, 0f, 0f);
            PlaceShovelDone();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            punch = Mathf.MoveTowards(punch, 0f, deltaTime * 5f);

            switch (state)
            {
                case State.Shovel:
                    if (Near(shovelOnGround.position, PickReach)) PickUp();
                    break;
                case State.Dig:
                    Dig(deltaTime);
                    break;
                case State.Open:
                    Reveal(deltaTime);
                    break;
            }

            Animate(deltaTime);
            MoveClods(deltaTime);
        }

        private bool Near(Vector3 point, float reach)
        {
            Vector3 away = player.transform.position - point;
            away.y = 0f;
            return away.sqrMagnitude <= reach * reach;
        }

        private void PickUp()
        {
            state = State.Dig;
            shovelOnGround.gameObject.SetActive(false);
            shovelHeld.SetParent(player.Model, false);
            shovelHeld.localScale = ShovelScale;
            shovelHeld.gameObject.SetActive(true);
            grip = CarryGrip;
            gripWeight = 0f;
            sounds.PlayKnock(shovelOnGround.position, 1.4f);
            effects.Sparkle(shovelOnGround.position + Vector3.up * 0.8f, 10);
        }

        // ---------------------------------------------------------------- Kazma

        private void Dig(float deltaTime)
        {
            bool near = Near(digTarget.position, DigReach);
            atPit = near;
            if (prompt.activeSelf != near) prompt.SetActive(near);
            if (near)
            {
                fill.fillAmount = hits / (float)Hits;
                keyCap.localScale = Vector3.one * (1f - punch * 0.22f + Mathf.Sin(Time.time * 6f) * 0.04f);
                Keyboard keys = Keyboard.current;
                if (keys != null && keys.eKey.wasPressedThisFrame && !HarborPlayer.InputBlocked && hits < Hits)
                {
                    punch = 1f;
                    if (stroke < 0f) BeginStroke();
                    else queued = true;
                }
            }

            if (stroke >= 0f) AdvanceStroke(deltaTime);
        }

        private void BeginStroke()
        {
            stroke = 0f;
            stabbed = false;
            thrown = false;
            throwBudget = 0;
            side = -side;
        }

        private void AdvanceStroke(float deltaTime)
        {
            stroke += deltaTime / StrokeSeconds;

            // Oyuncu çukurun yan tarafına geçer ve ona döner: kamera kürek savruşunu yandan görür, toprak sahne dışına, arkaya uçar.
            Vector3 stand = mark.transform.position + Vector3.left * StandDistance;
            Vector3 toStand = stand - player.transform.position;
            toStand.y = 0f;
            if (toStand.sqrMagnitude > 0.0004f)
                player.transform.position += Vector3.ClampMagnitude(toStand, deltaTime * 4f);

            Vector3 toPit = mark.transform.position - player.transform.position;
            toPit.y = 0f;
            if (toPit.sqrMagnitude > 0.01f)
                player.Model.rotation = Quaternion.Slerp(player.Model.rotation, Quaternion.LookRotation(toPit, Vector3.up),
                    Mathf.Clamp01(deltaTime * 16f));

            if (!stabbed && stroke >= StabAt)
            {
                stabbed = true;
                Stab();
            }

            if (!thrown && stroke >= ThrowAt)
            {
                thrown = true;
                throwBudget = 14;
            }

            if (throwBudget > 0 && stroke < ThrowEnd) ThrowEarth(deltaTime);

            if (stroke < 1f) return;
            stroke = -1f;
            throwBudget = 0;
            if (hits >= Hits) Finish();
            else if (queued)
            {
                queued = false;
                BeginStroke();
            }
        }

        // Kürek toprağa saplanır: çukur büyür, sandık biraz yükselir, etrafa toz kalkar.
        private void Stab()
        {
            hits++;
            if (hits == 1)
            {
                mark.SetActive(false);
                pit.gameObject.SetActive(true);
                mounds.gameObject.SetActive(true);
                chest.gameObject.SetActive(true);
                chestY = -BuriedDepth;
            }

            sounds.PlayDig(mark.transform.position);
            Vector3 at = mark.transform.position;
            for (int i = 0; i < 5; i++)
            {
                Vector3 velocity = new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(1.2f, 2.2f),
                    UnityEngine.Random.Range(-1.2f, 1.2f));
                Spawn(at + new Vector3(0f, 0.1f, 0f), velocity, UnityEngine.Random.Range(0.06f, 0.1f));
            }
        }

        // Kürek omzun üstünden arkaya savrulurken toprak parçaları arkaya doğru uçar.
        private void ThrowEarth(float deltaTime)
        {
            throwAccumulator += deltaTime * 80f;
            Vector3 back = -player.Model.forward;
            Vector3 right = player.Model.right * side;
            while (throwAccumulator >= 1f && throwBudget > 0)
            {
                throwAccumulator -= 1f;
                throwBudget--;
                Vector3 velocity = back * UnityEngine.Random.Range(2.2f, 4.2f) + right * UnityEngine.Random.Range(-0.4f, 1.6f)
                                   + Vector3.up * UnityEngine.Random.Range(1.8f, 3.6f);
                Vector3 origin = shovelHeld.position + UnityEngine.Random.insideUnitSphere * 0.12f;
                Spawn(origin, velocity, UnityEngine.Random.Range(0.1f, 0.2f));
            }
        }

        private void Spawn(Vector3 position, Vector3 velocity, float size)
        {
            foreach (Clod clod in clods)
            {
                if (clod.active) continue;
                clod.active = true;
                clod.rest = -1f;
                clod.velocity = velocity;
                clod.spin = UnityEngine.Random.insideUnitSphere * 540f;
                clod.node.position = position;
                clod.node.localScale = Vector3.one * size;
                clod.node.gameObject.SetActive(true);
                return;
            }
        }

        private void MoveClods(float deltaTime)
        {
            float ground = mark.transform.position.y + 0.04f;
            foreach (Clod clod in clods)
            {
                if (!clod.active) continue;
                if (clod.rest < 0f)
                {
                    clod.velocity.y -= Gravity * deltaTime;
                    Vector3 next = clod.node.position + clod.velocity * deltaTime;
                    clod.node.Rotate(clod.spin * deltaTime, Space.World);
                    if (next.y <= ground && clod.velocity.y < 0f)
                    {
                        next.y = ground;
                        clod.rest = 0f;
                    }

                    clod.node.position = next;
                    continue;
                }

                // Yere düşen parça biraz durur, sonra küçülüp kaybolur.
                clod.rest += deltaTime;
                if (clod.rest > 0.35f) clod.node.localScale *= 1f - Mathf.Clamp01(deltaTime * 7f);
                if (clod.rest > 0.75f)
                {
                    clod.active = false;
                    clod.node.gameObject.SetActive(false);
                }
            }
        }

        private void Finish()
        {
            state = State.Open;
            openTime = 0f;
            found = true;
            prompt.SetActive(false);
            cameraRig.Peek(chest.position + Vector3.up * 0.6f, 4f, 0.8f);
            Finished?.Invoke();
        }

        // Son vuruştan sonra sandık tamamen çıkar, kapağı açılır, altın parlar.
        private void Reveal(float deltaTime)
        {
            float before = openTime;
            openTime += deltaTime;
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((openTime - 0.9f) / 0.8f));
            lid.localRotation = Quaternion.Euler(110f * open, 0f, 0f);
            if (before < 0.9f && openTime >= 0.9f)
            {
                effects.Sparkle(chest.position + Vector3.up * 0.8f, 40);
                sounds.PlayPurchase();
            }

            if (openTime < 1.8f) return;
            effects.Sparkle(chest.position + Vector3.up * 1.1f, 30);
            sounds.PlayCoins();
            PlaceShovelDone();
            state = State.Done;
        }

        private void PlaceShovelDone()
        {
            shovelHeld.SetParent(shovelDone.parent, false);
            shovelHeld.localPosition = shovelDone.localPosition;
            shovelHeld.localRotation = shovelDone.localRotation;
            shovelHeld.localScale = shovelDone.localScale;
            shovelHeld.gameObject.SetActive(true);
        }

        private void Animate(float deltaTime)
        {
            if (hits <= 0 || state == State.Done) return;
            float t = hits / (float)Hits;
            float scale = Mathf.Lerp(0.35f, 1f, t);
            pit.localScale = Vector3.MoveTowards(pit.localScale, new Vector3(scale, 1f, scale), deltaTime * 2f);
            float heap = Mathf.Max(0.12f, t);
            mounds.localScale = Vector3.MoveTowards(mounds.localScale, Vector3.one * heap, deltaTime * 2f);

            float wanted = state == State.Open ? 0f : -BuriedDepth * (1f - t);
            chestY = Mathf.MoveTowards(chestY, wanted, deltaTime * RiseSpeed);
            chest.localPosition = chestRest + Vector3.up * chestY;
        }

        // ---------------------------------------------------------------- Kürek tutma

        // Model uzayında: sağ elin yeri, kürek ucunun yönü (yaw: yana, pitch: aşağı) ve sol elin ağırlığı.
        // Kürek omuzda taşınır; çukurun başında iki elle tutulur.
        private static readonly Grip CarryGrip = new Grip { hand = new Vector3(0.3f, 0.82f, 0.12f), yaw = 170f, pitch = -35f, left = 0f };

        private static readonly float[] KeyAt = { 0f, 0.2f, 0.46f, 0.54f, 0.64f, 0.74f, 0.86f, 1f };

        private static readonly Grip[] Keys =
        {
            new Grip { hand = new Vector3(0.06f, 0.78f, 0.30f), yaw = 0f, pitch = 35f, left = 1f },
            new Grip { hand = new Vector3(0.06f, 0.96f, 0.14f), yaw = 0f, pitch = 12f, left = 1f },
            new Grip { hand = new Vector3(0.06f, 0.80f, 0.30f), yaw = 0f, pitch = 65f, left = 1f },
            new Grip { hand = new Vector3(0.06f, 0.72f, 0.36f), yaw = 0f, pitch = 72f, left = 1f },
            new Grip { hand = new Vector3(0.08f, 0.92f, 0.16f), yaw = 20f, pitch = 25f, left = 1f },
            new Grip { hand = new Vector3(0.12f, 0.98f, 0.10f), yaw = 150f, pitch = -35f, left = 1f },
            new Grip { hand = new Vector3(0.12f, 0.98f, 0.10f), yaw = 150f, pitch = -30f, left = 1f },
            new Grip { hand = new Vector3(0.06f, 0.78f, 0.30f), yaw = 0f, pitch = 35f, left = 1f }
        };

        private Grip Wanted()
        {
            if (stroke >= 0f)
            {
                int i = 1;
                while (i < KeyAt.Length - 1 && stroke > KeyAt[i]) i++;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(KeyAt[i - 1], KeyAt[i], stroke));
                Grip pose = Grip.Lerp(Keys[i - 1], Keys[i], u);
                pose.yaw *= side;
                return pose;
            }

            if (!atPit && state != State.Open) return CarryGrip;
            Grip ready = Keys[0];
            ready.hand.y += Mathf.Sin(Time.time * 2.2f) * 0.012f;
            return ready;
        }

        private void LateUpdate()
        {
            bool holding = state == State.Dig || state == State.Open;
            float deltaTime = Time.deltaTime;
            gripWeight = Mathf.MoveTowards(gripWeight, holding ? 1f : 0f, deltaTime * 6f);
            if (!holding) return;

            grip = Grip.Lerp(grip, Wanted(), Mathf.Clamp01(deltaTime * (stroke >= 0f ? 45f : 9f)));

            Transform model = player.Model;
            float yaw = grip.yaw * Mathf.Deg2Rad;
            float pitch = grip.pitch * Mathf.Deg2Rad;
            Vector3 local = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), -Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));
            Vector3 aim = model.TransformDirection(local);

            Reach(upperArmRight, lowerArmRight, handRight, model.TransformPoint(grip.hand), 1f, gripWeight);
            Vector3 hand = handRight.position;
            float leftWeight = gripWeight * grip.left;
            if (leftWeight > 0.001f)
                Reach(upperArmLeft, lowerArmLeft, handLeft, hand + aim * 0.26f, -1f, leftWeight);

            // Kürek sağ elden tutulur; sap eldeki noktadan geriye, ucu öne bakar.
            Vector3 up = -aim;
            Vector3 heading = Vector3.ProjectOnPlane(new Vector3(aim.x, 0f, aim.z), up);
            if (heading.sqrMagnitude < 0.0001f) heading = Vector3.ProjectOnPlane(model.forward, up);
            shovelHeld.SetPositionAndRotation(hand + aim * GripFromTip, Quaternion.LookRotation(heading.normalized, up));
        }

        /// <summary>İki kemikli kol: dirsek dışa ve aşağı bükülür, el hedefe gider (CarryPose ile aynı çözüm).</summary>
        private void Reach(Transform upper, Transform lower, Transform hand, Vector3 target, float sideSign, float weight)
        {
            float first = Vector3.Distance(upper.position, lower.position);
            float second = Vector3.Distance(lower.position, hand.position);
            Vector3 toward = target - upper.position;
            float distance = Mathf.Clamp(toward.magnitude, Mathf.Abs(first - second) + 0.01f, first + second - 0.01f);
            toward.Normalize();
            float along = (first * first - second * second + distance * distance) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 pole = player.Model.TransformDirection(new Vector3(sideSign * 0.8f, -0.6f, -0.35f));
            Vector3 bend = Vector3.ProjectOnPlane(pole, toward).normalized;

            Aim(upper, lower, toward * along + bend * aside, weight);
            Aim(lower, hand, target - lower.position, weight);
        }

        private static void Aim(Transform bone, Transform child, Vector3 direction, float weight)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f) return;
            Quaternion goal = Quaternion.FromToRotation(current.normalized, direction.normalized) * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation, goal, weight);
        }
    }
}

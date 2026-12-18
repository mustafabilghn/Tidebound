using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tidebound
{
    /// <summary>
    /// Su altının arkadan kamerası (dalış ve denizaltı ortak). Fare bakış yönünü döndürür (imleç ortaya kilitlenir); kamera
    /// hedefin arkasında ve biraz üstünde durur, böylece ekranın ortasındaki nişan hedefin üstünde kalır. Araya zemin ya da
    /// kaya girerse yaklaşır, sırt duvara dayanınca yukarıdan bakar.
    /// </summary>
    public sealed class ChaseLook
    {
        private const float Sensitivity = 0.11f;
        private const float MinPitch = -65f;
        private const float MaxPitch = 70f;
        private const float Comfort = 5f;
        private const float Closest = 2.5f;
        // Sıkışınca kameranın denediği ek eğimler (derece): önce olduğu gibi, sonra yukarıdan, en son alttan.
        private static readonly float[] Raises = { 0f, 15f, 30f, 45f, -15f };

        private readonly Func<Vector3, float> floorAt;
        private bool relock;
        private float reach;
        private float raise;
        private float raiseVelocity;
        private Vector3 pivot;
        private Vector3 pivotVelocity;

        public ChaseLook(Func<Vector3, float> floorAt) => this.floorAt = floorAt;

        public float Yaw { get; private set; }
        /// <summary>Artı değer aşağı bakar.</summary>
        public float Pitch { get; private set; }
        public Quaternion Rotation => Quaternion.Euler(Pitch, Yaw, 0f);

        public void Begin(float yaw, float pitch, Vector3 target, float distance)
        {
            Yaw = yaw;
            Pitch = pitch;
            pivot = target;
            pivotVelocity = Vector3.zero;
            reach = distance;
            raise = 0f;
            raiseVelocity = 0f;
            relock = false;
            Lock(true);
        }

        public void End() => Lock(false);

        private static void Lock(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        /// <summary>
        /// Her karede çağrılır. <paramref name="blocked"/> iken (günlük açık) imleç serbesttir. Dönüş: fare şu an bakışı
        /// yönetiyor mu (yani tıklama atış sayılır mı).
        /// </summary>
        public bool Turn(bool blocked)
        {
            if (blocked)
            {
                if (Cursor.lockState != CursorLockMode.None) Lock(false);
                relock = true;
                return false;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            if (relock)
            {
                relock = false;
                Lock(true);
                return false;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                // Esc ile serbest kalan imleç bir tıklamayla geri kilitlenir; o tıklama atış sayılmaz.
                if (mouse.leftButton.wasPressedThisFrame) Lock(true);
                return false;
            }

            Vector2 delta = mouse.delta.ReadValue() * (Sensitivity * GameSettings.LookSensitivity);
            Yaw = Mathf.Repeat(Yaw + delta.x, 360f);
            Pitch = Mathf.Clamp(Pitch + (GameSettings.InvertLook ? delta.y : -delta.y), MinPitch, MaxPitch);
            return true;
        }

        /// <summary>
        /// Kamerayı hedefin arkasına koyar; hedef ekranın ortasının altında görünür. <paramref name="surfaceY"/> altında su yüzeyi
        /// olan yerlerde kameranın geçemeyeceği yüksekliktir (yoksa sonsuz verilir).
        /// </summary>
        public void Place(HarborCamera rig, Vector3 target, float height, float distance, float surfaceY, float deltaTime)
        {
            float step = Mathf.Max(deltaTime, 0.0001f);
            pivot = Vector3.SmoothDamp(pivot, target, ref pivotVelocity, 0.08f, Mathf.Infinity, step);

            // Araya bir şey girmeyen en uzak mesafe; rahat mesafe kalmıyorsa başka bir eğim denenir.
            float wantRaise = 0f;
            float want = Closest;
            foreach (float extra in Raises)
            {
                Quaternion turned = Turned(Pitch + extra);
                float d = distance;
                while (d > Closest && !Clear(target, At(turned, height, d))) d -= 0.5f;
                if (d > want)
                {
                    want = d;
                    wantRaise = extra;
                }

                if (d >= Comfort) break;
            }

            raise = Mathf.SmoothDamp(raise, wantRaise, ref raiseVelocity, 0.18f, Mathf.Infinity, step);
            reach = Mathf.Lerp(reach, want, 1f - Mathf.Exp((want < reach ? -18f : -3f) * deltaTime));

            float pitch = Mathf.Clamp(Pitch + raise, -80f, 85f);
            Vector3 position = At(Turned(pitch), height, reach);
            // Su yüzeyinin üstüne çıkmaz; bastırılınca bakış hedefe göre yeniden kurulur ki hedef ekrandaki yerinde kalsın.
            float ceiling = surfaceY - 0.6f;
            if (position.y > ceiling)
            {
                position.y = ceiling;
                Vector3 to = pivot - position;
                pitch = (Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) - Mathf.Atan2(height, reach)) * Mathf.Rad2Deg;
            }

            rig.Control(position, Turned(pitch), 58f);
        }

        private Quaternion Turned(float pitch) => Quaternion.Euler(Mathf.Clamp(pitch, -80f, 85f), Yaw, 0f);

        private Vector3 At(Quaternion rotation, float height, float distance) => pivot + rotation * new Vector3(0f, height, -distance);

        private bool Clear(Vector3 target, Vector3 eye)
        {
            Vector3 probe = eye;
            return !DiveRocks.Push(ref probe, 0.4f, out _)
                && floorAt(eye) + 0.8f < eye.y
                && !DiveRocks.Blocks(target, eye, out _)
                && !Physics.Linecast(target, eye, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}

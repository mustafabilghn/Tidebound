using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// İkinci kayık: tayfa kendi başına en yakın sürüye kürek çeker, ambarını doldurur, döner ve kalamarı tezgâha
    /// boşaltır. Dev kalamara dokunmaz.
    /// </summary>
    public sealed class Deckhand : MonoBehaviour
    {
        private enum State
        {
            Looking,
            Rowing,
            Scooping,
            Returning,
            Unloading
        }

        [SerializeField] private Harbor harbor;
        [SerializeField] private SquidWaters waters;
        [SerializeField] private Transform hull;
        [SerializeField] private Transform mooring;
        [SerializeField] private FishStack counter;
        [Tooltip("Ambarında görünen kalamarlar.")]
        [SerializeField] private GameObject[] load = new GameObject[0];
        [SerializeField] private ParticleSystem wake;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;

        private State state;
        private SquidShoal target;
        private float timer;
        private int carried;
        private int unloaded;

        private void OnEnable()
        {
            state = State.Looking;
            carried = 0;
            timer = 0.5f;
            transform.position = mooring.position;
            hull.rotation = mooring.rotation;
            Show();
            Wake(false);
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            timer -= deltaTime;
            bool rowing = false;

            switch (state)
            {
                case State.Looking:
                    if (timer > 0f) break;
                    target = waters.Nearest(transform.position);
                    if (target != null) state = State.Rowing;
                    else if (carried > 0) state = State.Returning;
                    else timer = 0.6f;
                    break;

                case State.Rowing:
                    if (!target.Available)
                    {
                        state = State.Looking;
                        break;
                    }

                    rowing = true;
                    // Sürünün biraz güneyinde durur; oyuncunun kayığıyla üst üste binmesin.
                    if (!Row(target.transform.position + new Vector3(0.9f, 0f, -0.9f), deltaTime)) break;
                    timer = harbor.DeckhandScoopSeconds(waters.IsNight);
                    state = State.Scooping;
                    break;

                case State.Scooping:
                    if (timer > 0f) break;
                    Vector3 from = target.transform.position + Vector3.up * 0.2f;
                    // Ağ ile bir atışta birden çok kalamar çıkar.
                    int caught = 0;
                    while (caught < harbor.DeckhandPerScoop && carried < harbor.DeckhandHold && target.Take())
                    {
                        caught++;
                        carried++;
                    }

                    if (caught > 0)
                    {
                        effects.Splash(from, 8 * caught);
                        Show();
                    }

                    timer = harbor.DeckhandScoopSeconds(waters.IsNight);
                    if (carried >= harbor.DeckhandHold) state = State.Returning;
                    else if (!target.Available) state = State.Looking;
                    break;

                case State.Returning:
                    rowing = true;
                    if (!Row(mooring.position, deltaTime)) break;
                    hull.rotation = mooring.rotation;
                    unloaded = 0;
                    timer = 0.4f;
                    state = State.Unloading;
                    break;

                case State.Unloading:
                    if (timer > 0f) break;
                    if (carried > 0)
                    {
                        carried--;
                        harbor.AddToCounter(FishKind.Squid, 1, transform.position);
                        counter.Receive(FishKind.Squid, transform.position + Vector3.up * 0.9f, 0.5f, 1.8f);
                        sounds.PlayTransfer(++unloaded);
                        Show();
                        timer = harbor.Config.transferSeconds * 1.5f;
                    }
                    else
                    {
                        timer = 0.8f;
                        state = State.Looking;
                    }

                    break;
            }

            Wake(rowing);
        }

        /// <summary>Noktaya kürek çeker; varınca true.</summary>
        private bool Row(Vector3 point, float deltaTime)
        {
            point = waters.Clamp(point, 0.8f);
            point.y = 0f;
            Vector3 offset = point - transform.position;
            float step = harbor.DeckhandSpeed * deltaTime;
            if (offset.magnitude <= step)
            {
                transform.position = point;
                return true;
            }

            transform.position += offset.normalized * step;
            hull.rotation = Quaternion.RotateTowards(hull.rotation, Quaternion.LookRotation(offset), 180f * deltaTime);
            return false;
        }

        private void Show()
        {
            for (int i = 0; i < load.Length; i++) load[i].SetActive(i < carried);
        }

        private void Wake(bool on)
        {
            ParticleSystem.EmissionModule emission = wake.emission;
            emission.enabled = on;
        }
    }
}

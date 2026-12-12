using TMPro;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Müşterilerin bıraktığı para. Oyuncu yanından geçince toplar; o tezgâhın kasiyeri varsa kasiyer toplar.
    /// </summary>
    public sealed class MoneyPile : MonoBehaviour
    {
        private const float CashierDelay = 0.7f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private FishKind kind;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField, Min(0.3f)] private float radius = 1f;
        [SerializeField] private Transform marker;
        [SerializeField] private GameObject[] coins = new GameObject[0];
        [SerializeField] private GameObject label;
        [SerializeField] private TMP_Text labelText;
        [Tooltip("Oyuncuya uçan paraların hedefi.")]
        [SerializeField] private Transform playerPocket;
        [Tooltip("Kasiyere uçan paraların hedefi.")]
        [SerializeField] private Transform cashierPocket;

        private float wait;
        private int lastAmount = -1;

        public Transform Target => transform;

        private void Update()
        {
            int amount = harbor.MoneyOf(kind);
            if (amount != lastAmount)
            {
                lastAmount = amount;
                int shown = Mathf.Clamp(amount, 0, coins.Length);
                for (int i = 0; i < coins.Length; i++) coins[i].SetActive(i < shown);
                labelText.text = $"{GoldText.Short(amount)} Gold";
            }

            // Bilet masasının kasiyeri yoktur: akvaryum parasını oyuncu yürüyerek toplar.
            bool cashier = kind != FishKind.Tickets && harbor.Owns(Harbor.CashierFor(kind));
            // Kasiyer parayı kendisi toplar; o zaman tutar yazısı gereksiz.
            bool showLabel = amount > 0 && !cashier;
            if (label.activeSelf != showLabel) label.SetActive(showLabel);
            float pulse = amount > 0 && !cashier ? 1f + Mathf.Sin(Time.time * 5f) * 0.07f : 1f;
            marker.localScale = new Vector3(pulse, 1f, pulse);

            if (amount <= 0)
            {
                wait = CashierDelay;
                return;
            }

            if (cashier)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f) Collect(cashierPocket);
                return;
            }

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= radius * radius) Collect(playerPocket);
        }

        private void Collect(Transform pocket)
        {
            int gold = harbor.CollectMoney(kind);
            if (gold <= 0) return;

            wait = CashierDelay;
            int flying = Mathf.Clamp(gold, 1, 8);
            for (int i = 0; i < flying; i++)
            {
                Vector3 from = transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.2f, Random.Range(-0.3f, 0.3f));
                effects.FlyCoin(from, pocket, 0.3f + i * 0.04f, 1.1f);
            }

            effects.Sparkle(transform.position + Vector3.up * 0.4f, 14);
            sounds.PlayCoins();
        }
    }
}

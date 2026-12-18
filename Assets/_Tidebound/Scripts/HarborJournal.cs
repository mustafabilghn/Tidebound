using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Balık günlüğü: bir sayfada bir balık ailesi. Her ailenin ilk türü ilk yakalamada kendiliğinden bulunur;
    /// kalan üçü yakalamalar sırasında nadir çıkar (Altın Levrek ve Dev Kalamar kendi olaylarıyla). Bulunan türün
    /// altını günlük açılıp karta tıklanınca bir kez verilir. Oyun günlük açıkken de akmaya devam eder.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class HarborJournal : MonoBehaviour
    {
        private const int Unseen = 0;
        private const int Found = 1;
        private const int Claimed = 2;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private GameObject bookRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text pageText;
        [SerializeField] private JournalCard[] cards = new JournalCard[0];
        [SerializeField] private JournalTab[] tabs = new JournalTab[0];
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeZone;
        [SerializeField] private Sprite[] icons = new Sprite[0];
        [SerializeField] private Sprite[] silhouettes = new Sprite[0];
        [Header("HUD düğmesi")]
        [SerializeField] private Button openButton;
        [SerializeField] private RectTransform openRect;
        [SerializeField] private GameObject openBadge;

        private readonly int[] state = new int[FishSpecies.Count];
        private readonly int[] misses = new int[FishSpecies.Pages];
        private int page;
        private float punch;
        private float badgePulse;

        public bool IsOpen => bookRoot.activeSelf;

        /// <summary>Tür günlükte bulunmuş mu (ödülü alınmış olsun olmasın); akvaryum yalnız bulunan türü sergiler.</summary>
        public bool IsDiscovered(int slot) => state[slot] != Unseen;
        public bool HasReward { get; private set; }

        private void Awake()
        {
            bookRoot.SetActive(false);
            HarborPlayer.InputBlocked = false;
            openButton.onClick.AddListener(Toggle);
            previousButton.onClick.AddListener(() => Turn(-1));
            nextButton.onClick.AddListener(() => Turn(1));
            closeZone.onClick.AddListener(Close);
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].Button.onClick.AddListener(() => Claim(FishSpecies.PageStart(page) + index));
            }

            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].Button.onClick.AddListener(() => ShowPage(index));
            }

            Refresh();
        }

        private void OnEnable()
        {
            harbor.Landed += OnLanded;
            harbor.Special += OnSpecial;
        }

        private void OnDisable()
        {
            harbor.Landed -= OnLanded;
            harbor.Special -= OnSpecial;
            HarborPlayer.InputBlocked = false;
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && !SettingsMenu.Blocking && !RewardedAd.Showing && !QuickUpgrade.Blocking && !PlatformLink.Loading)
            {
                if (keys.jKey.wasPressedThisFrame) Toggle();
                else if (IsOpen)
                {
                    if (keys.escapeKey.wasPressedThisFrame) Close();
                    if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) Turn(-1);
                    if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) Turn(1);
                }
            }

            float deltaTime = Time.unscaledDeltaTime;
            punch = Mathf.MoveTowards(punch, 0f, deltaTime * 2.2f);
            badgePulse += deltaTime * 5f;
            float scale = 1f + Mathf.Sin(punch * Mathf.PI) * 0.25f;
            openRect.localScale = Vector3.one * scale;
            openBadge.transform.localScale = Vector3.one * (1f + Mathf.Sin(badgePulse) * 0.1f);
        }

        // ---------------------------------------------------------------- Kayıt

        public void WriteTo(SaveData data)
        {
            data.speciesFound.Clear();
            data.speciesClaimed.Clear();
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Found) data.speciesFound.Add(((SpeciesId)i).ToString());
                else if (state[i] == Claimed) data.speciesClaimed.Add(((SpeciesId)i).ToString());
            }

            data.journalMisses = (int[])misses.Clone();
        }

        public void Restore(SaveData data)
        {
            for (int i = 0; i < state.Length; i++)
            {
                string name = ((SpeciesId)i).ToString();
                state[i] = data.speciesClaimed.Contains(name) ? Claimed
                    : data.speciesFound.Contains(name) ? Found
                    : Unseen;
            }

            for (int i = 0; i < misses.Length; i++)
                misses[i] = data.journalMisses != null && i < data.journalMisses.Length ? data.journalMisses[i] : 0;

            Refresh();
        }

#if UNITY_EDITOR
        /// <summary>Yalnızca editörde, deneme için: ilk üç sayfa ile dördüncü sayfanın ilk türü bulunmuş sayılır.</summary>
        public void TestDiscover()
        {
            for (int slot = 0; slot < FishSpecies.PageStart(3) + 1; slot++) state[slot] = Claimed;
            Refresh();
        }

        /// <summary>Yalnızca editörde, deneme için: koşula uyan türler bulunmuş ve ödülü alınmış sayılır.</summary>
        public void TestDiscover(System.Predicate<int> which)
        {
            for (int slot = 0; slot < state.Length; slot++)
                if (which(slot)) state[slot] = Claimed;
            Refresh();
        }

        /// <summary>Yalnızca editörde, deneme için: bütün türler bulunmuş ve ödülü alınmış sayılır.</summary>
        public void TestDiscoverAll()
        {
            for (int slot = 0; slot < state.Length; slot++) state[slot] = Claimed;
            Refresh();
        }

        /// <summary>Yalnızca editörde, deneme için: dalış bölgesinde bulunan her tür (ilk beş sayfa) yakalanmış ve ödülü alınmış sayılır; dev kalamar derindedir, hariç.</summary>
        public void TestDiscoverDive()
        {
            for (int slot = 0; slot < FishSpecies.PageStart(5); slot++)
                if (slot != (int)SpeciesId.GiantSquid) state[slot] = Claimed;
            Refresh();
        }
#endif

        // ---------------------------------------------------------------- Keşif

        private void OnLanded(FishKind kind, Vector3 at)
        {
            int family = FishSpecies.PageOf(kind);
            if (family < 0) return;

            int starter = FishSpecies.PageStart(family);
            if (state[starter] == Unseen)
            {
                // İlk balık: ödülsüz, kendiliğinden günlüğe işlenir.
                state[starter] = Claimed;
                Celebrate(at, false);
                Refresh();
                return;
            }

            HarborConfig config = harbor.Config;
            float scale = family < config.rareFindScale.Length ? config.rareFindScale[family] : 1f;
            float chance = Mathf.Min(config.rareFindMax, config.rareFindChance + config.rareFindPity * misses[family]) * scale;
            if (Random.value >= chance)
            {
                misses[family]++;
                return;
            }

            int pick = RandomUnseen(family);
            if (pick < 0) return;
            misses[family] = 0;
            Discover(pick, at);
        }

        private void OnSpecial(SpeciesId id, Vector3 at)
        {
            int slot = (int)id;
            if (state[slot] != Unseen) return;
            Discover(slot, at);
        }

        /// <summary>Sayfadaki, rastgele çıkabilecek ve henüz bulunmamış türlerden biri; yoksa -1.</summary>
        private int RandomUnseen(int family)
        {
            int count = 0;
            int pick = -1;
            for (int i = 1; i < FishSpecies.PageSize(family); i++)
            {
                int slot = FishSpecies.PageStart(family) + i;
                if (state[slot] != Unseen || FishSpecies.FoundByEvent(slot)) continue;
                // Eşit olasılıkla seçmek için rezervuar örneklemesi.
                count++;
                if (Random.Range(0, count) == 0) pick = slot;
            }

            return pick;
        }

        private void Discover(int slot, Vector3 at)
        {
            if (harbor.Config.speciesReward[slot] <= 0)
            {
                state[slot] = Claimed;
                Celebrate(at, false);
            }
            else
            {
                state[slot] = Found;
                Celebrate(at, true);
            }

            Refresh();
        }

        private void Celebrate(Vector3 at, bool reward)
        {
            if (at != Vector3.zero) effects.Sparkle(at + Vector3.up * 0.5f, reward ? 26 : 8);
            if (reward)
            {
                sounds.PlayGoal();
                punch = 1f;
            }
        }

        private void Claim(int slot)
        {
            if (state[slot] != Found) return;
            state[slot] = Claimed;
            harbor.AddBonus(harbor.Config.speciesReward[slot]);
            sounds.PlayCoins();
            Refresh();
        }

        // ---------------------------------------------------------------- Açma ve sayfalar

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        private void Open()
        {
            // Ödülü bekleyen ilk sayfaya gider; yoksa kaldığı sayfadan devam eder.
            for (int i = 0; i < FishSpecies.Pages; i++)
            {
                if (!PageHasReward(i)) continue;
                page = i;
                break;
            }

            bookRoot.SetActive(true);
            HarborPlayer.InputBlocked = true;
            Refresh();
        }

        private void Close()
        {
            bookRoot.SetActive(false);
            HarborPlayer.InputBlocked = false;
        }

        private void Turn(int direction)
        {
            ShowPage(Mathf.Clamp(page + direction, 0, FishSpecies.Pages - 1));
        }

        private void ShowPage(int index)
        {
            if (index == page) return;
            page = index;
            sounds.PlayPage();
            Refresh();
        }

        // Kilitli sayfanın balıkları, gölgeleri ve yeri gösterilmez; yalnız neyin açacağı yazar.
        private bool Revealed(int index) => FishSpecies.PageOpen(index) && (index < FishSpecies.FirstDeepPage || aquarium.SubReady);

        private bool PageHasReward(int index)
        {
            for (int i = 0; i < FishSpecies.PageSize(index); i++)
                if (state[FishSpecies.PageStart(index) + i] == Found) return true;
            return false;
        }

        /// <summary>
        /// Kartın sayfadaki yeri (kitap merkezine göre) ve ölçeği. 4 kartlı sayfada tek sıra büyük kartlar; daha kalabalık
        /// sayfada iki sıra küçük kart (6 kartta üçer, 8 kartta dörder, 10 kartta beşer).
        /// </summary>
        public static void CardLayout(int index, int count, out Vector2 position, out float scale)
        {
            if (count <= 4)
            {
                position = new Vector2((index - (count - 1) * 0.5f) * 360f, 52f);
                scale = 1f;
                return;
            }

            int columns = (count + 1) / 2;
            float gap = columns <= 3 ? 380f : columns == 4 ? 330f : 300f;
            // Derin deniz kartlarının altında iki satır (ipucu ve ödül) vardır; sıralar biraz daha açık durur.
            bool hinted = columns < 5;
            position = new Vector2((index % columns - (columns - 1) * 0.5f) * gap, index / columns == 0 ? (hinted ? 146f : 140f) : (hinted ? -140f : -135f));
            scale = 0.55f;
        }

        private void Refresh()
        {
            HasReward = false;
            for (int i = 0; i < tabs.Length; i++)
            {
                bool reward = PageHasReward(i);
                HasReward |= reward;
                tabs[i].Apply(i == page, !Revealed(i), reward);
            }

            openBadge.SetActive(HasReward);

            bool open = Revealed(page);
            titleText.text = open ? FishSpecies.TitleOfPage(page) : "???";
            subtitleText.text = open ? FishSpecies.PlaceOfPage(page) : "Build the submarine first";
            pageText.text = $"{page + 1} / {FishSpecies.Pages}";
            previousButton.gameObject.SetActive(page > 0);
            nextButton.gameObject.SetActive(page < FishSpecies.Pages - 1);

            int seen = 0;
            int size = FishSpecies.PageSize(page);
            for (int i = 0; i < cards.Length; i++)
            {
                bool used = open && i < size;
                cards[i].gameObject.SetActive(used);
                if (!used) continue;
                CardLayout(i, size, out Vector2 at, out float cardScale);
                var cardRect = (RectTransform)cards[i].transform;
                cardRect.anchoredPosition = at;
                cardRect.localScale = Vector3.one * cardScale;

                int slot = FishSpecies.PageStart(page) + i;
                int current = state[slot];
                if (current > Unseen) seen++;
                int reward = harbor.Config.speciesReward[slot];
                string unseen = FishSpecies.IsStarter(slot) ? "First catch" : $"{GoldText.Short(reward)} Gold";
                string done = reward > 0 ? "Collected" : "Discovered";
                cards[i].Apply(current == Unseen ? silhouettes[slot] : icons[slot], FishSpecies.NameOf(slot), current, unseen, done, reward);
            }

            countText.text = open ? $"Discovered  {seen} / {size}" : string.Empty;
        }
    }
}

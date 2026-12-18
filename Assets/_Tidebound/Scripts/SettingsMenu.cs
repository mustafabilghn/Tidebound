using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Ayarlar menüsü: Esc, P ya da sol üstteki dişli ile açılır ve oyunu duraklatır (zaman durur, oyun girdisi kapanır).
    /// Ortam sesleri menüde de çalar ki ses ayarı duyularak yapılsın. Günlük ya da görev penceresi açıkken Esc onları
    /// kapatır, menüyü açmaz.
    /// </summary>
    // Diğer pencerelerden önce çalışır: Esc'yi hangisinin alacağına burada karar verilir.
    [DefaultExecutionOrder(-300)]
    public sealed class SettingsMenu : MonoBehaviour
    {
        private static bool open;
        private static int closedFrame = -1;

        /// <summary>Menü açık.</summary>
        public static bool IsOpen => open;
        /// <summary>Menü açık ya da bu karede kapandı: diğer pencereler tuşları yok sayar.</summary>
        public static bool Blocking => open || closedFrame == Time.frameCount;

        [SerializeField] private GameObject panel;
        [SerializeField] private Button gearButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private TMP_Text masterText;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private TMP_Text effectsText;
        [SerializeField] private Slider ambienceSlider;
        [SerializeField] private TMP_Text ambienceText;
        [SerializeField] private Slider lookSlider;
        [SerializeField] private TMP_Text lookText;
        [SerializeField] private Button invertButton;
        [SerializeField] private TMP_Text invertText;
        [SerializeField] private Button fullscreenButton;
        [SerializeField] private TMP_Text fullscreenText;
        [SerializeField] private Button shadowsButton;
        [SerializeField] private TMP_Text shadowsText;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private FishOrders orders;
        [SerializeField] private DiveShop shop;
        [SerializeField] private Light sun;
        [SerializeField] private Aquarium aquarium;
        [Tooltip("Dalış açılana kadar görünmeyen satırlar.")]
        [SerializeField] private GameObject[] diveRows = new GameObject[0];
        [Tooltip("Denizaltı hazır olana kadar görünmeyen satırlar.")]
        [SerializeField] private GameObject[] subRows = new GameObject[0];
        [SerializeField] private TMP_Text openKeyText;
        [SerializeField] private TMP_Text menuKeyText;

        private LightShadows sunShadows;
        private AudioSource tick;
        private AudioClip tickClip;
        private float nextTick;
        private bool blockedBefore;
        private float scaleBefore = 1f;

        private void Awake()
        {
            open = false;
            closedFrame = -1;
            GameSettings.Load();
            sunShadows = sun.shadows;
            tick = gameObject.AddComponent<AudioSource>();
            tick.playOnAwake = false;
            tick.spatialBlend = 0f;
            tickClip = SoundSynth.Knock();

            gearButton.onClick.AddListener(Open);
            resumeButton.onClick.AddListener(Close);
            quitButton.onClick.AddListener(Quit);
            // Web sürümünde oyun sekme kapatılarak bırakılır.
#if UNITY_WEBGL && !UNITY_EDITOR
            quitButton.gameObject.SetActive(false);
            // Tam ekranı platform kendisi verir; oyunun kendi düğmesi yasaktır (CrazyGames).
            fullscreenButton.gameObject.SetActive(false);
            Transform fullscreenName = panel.transform.Find("Ad_Fullscreen");
            if (fullscreenName != null) fullscreenName.gameObject.SetActive(false);
            var resumeRect = (RectTransform)resumeButton.transform;
            resumeRect.anchoredPosition = new Vector2(0f, resumeRect.anchoredPosition.y);
            // Tarayıcıda Esc tam ekrandan çıkarır; oyun P'yi gösterir (Esc de çalışmaya devam eder).
            openKeyText.text = "P";
            menuKeyText.text = "P";
#endif
            masterSlider.onValueChanged.AddListener(value => { GameSettings.Master = value; Changed(true); });
            effectsSlider.onValueChanged.AddListener(value => { GameSettings.Effects = value; Changed(true); });
            ambienceSlider.onValueChanged.AddListener(value => { GameSettings.Ambience = value; Changed(false); });
            lookSlider.onValueChanged.AddListener(value => { GameSettings.LookSensitivity = value; Changed(false); });
            invertButton.onClick.AddListener(() => { GameSettings.InvertLook = !GameSettings.InvertLook; Changed(true); });
            shadowsButton.onClick.AddListener(() => { GameSettings.Shadows = !GameSettings.Shadows; Changed(true); });
            fullscreenButton.onClick.AddListener(() =>
            {
                // Ekran değişimi bir sonraki karede olur: yazı istenen değeri gösterir.
                bool full = !Screen.fullScreen;
                Screen.fullScreen = full;
                fullscreenText.text = OnOff(full);
                Tick();
            });

            panel.SetActive(false);
            Apply();
        }

        private void OnDisable()
        {
            if (open) Restore();
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null || !keys.escapeKey.wasPressedThisFrame && !keys.pKey.wasPressedThisFrame) return;
            if (RewardedAd.Showing || PlatformLink.Loading) return;
            if (open) Close();
            else if (!journal.IsOpen && !orders.IsOpen && !shop.IsOpen && !QuickUpgrade.Blocking) Open();
        }

        public void Open()
        {
            if (open) return;
            open = true;
            blockedBefore = HarborPlayer.InputBlocked;
            HarborPlayer.InputBlocked = true;
            scaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            Refresh();
            panel.SetActive(true);
        }

        public void Close()
        {
            if (!open) return;
            Restore();
            closedFrame = Time.frameCount;
            panel.SetActive(false);
            GameSettings.Save();
        }

        private void Restore()
        {
            open = false;
            HarborPlayer.InputBlocked = blockedBefore;
            Time.timeScale = scaleBefore;
        }

        private void Refresh()
        {
            bool dive = aquarium.DiveOwned;
            foreach (GameObject row in diveRows) row.SetActive(dive);
            bool sub = aquarium.SubReady;
            foreach (GameObject row in subRows) row.SetActive(sub);
            masterSlider.SetValueWithoutNotify(GameSettings.Master);
            effectsSlider.SetValueWithoutNotify(GameSettings.Effects);
            ambienceSlider.SetValueWithoutNotify(GameSettings.Ambience);
            lookSlider.SetValueWithoutNotify(GameSettings.LookSensitivity);
            fullscreenText.text = OnOff(Screen.fullScreen);
            Labels();
        }

        private void Changed(bool audible)
        {
            Apply();
            Labels();
            if (audible) Tick();
        }

        private void Apply()
        {
            AudioListener.volume = Platform.Volume;
            sun.shadows = GameSettings.Shadows ? sunShadows : LightShadows.None;
        }

        private void Labels()
        {
            masterText.text = Percent(GameSettings.Master);
            effectsText.text = Percent(GameSettings.Effects);
            ambienceText.text = Percent(GameSettings.Ambience);
            lookText.text = Percent(GameSettings.LookSensitivity);
            invertText.text = OnOff(GameSettings.InvertLook);
            shadowsText.text = OnOff(GameSettings.Shadows);
        }

        // Ayarlanan yükseklik duyulsun diye küçük bir tık (art arda gelmez).
        private void Tick()
        {
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 0.12f;
            tick.PlayOneShot(tickClip, SoundMix.Knock * GameSettings.Effects);
        }

        private static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";
        private static string OnOff(bool on) => on ? "On" : "Off";

        private static void Quit()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

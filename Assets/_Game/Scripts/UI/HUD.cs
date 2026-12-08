using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldEnder
{
    /// <summary>
    /// The always-visible numbers: Light, income, Embers, which sun, and the sun's health bar.
    /// Also shows the "While you were away" popup, a short toast for each sun devoured,
    /// a bigger popup for Great Suns (new troop) and the chapter-complete popup.
    /// Put on the main UI Canvas and drag in the pieces.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [Header("Top bar")]
        [SerializeField] TMP_Text lightText;
        [SerializeField] TMP_Text incomeText;
        [SerializeField] TMP_Text embersText;
        [SerializeField] TMP_Text elementPointsText;
        [SerializeField] TMP_Text sunText;

        [Header("Sun health bar")]
        [Tooltip("Image Type Filled, Fill Method Horizontal. Shows health LEFT, so it drains as you hit.")]
        [SerializeField] Image healthFill;
        [SerializeField] TMP_Text healthText;
        [SerializeField] float fillSmoothing = 10f;

        [Header("Kill toast (small, fades by itself)")]
        [SerializeField] GameObject killToast;
        [SerializeField] TMP_Text killToastText;
        [SerializeField] float toastSeconds = 2f;

        [Header("Popups (optional)")]
        [SerializeField] GameObject offlinePopup;
        [SerializeField] TMP_Text offlineText;
        [SerializeField] GameObject greatSunPopup;
        [SerializeField] TMP_Text greatSunText;
        [SerializeField] GameObject chapterPopup;

        float shownFill = 1f;
        float toastTimer;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) { Debug.LogError("HUD: no GameManager in the scene."); enabled = false; return; }

            gm.SunDevoured += OnSunDevoured;
            gm.TroopUnlocked += OnTroopUnlocked;
            gm.ChapterComplete += OnChapterComplete;

            ShowOfflinePopup(gm);
            if (killToast != null) killToast.SetActive(false);
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.SunDevoured -= OnSunDevoured;
            gm.TroopUnlocked -= OnTroopUnlocked;
            gm.ChapterComplete -= OnChapterComplete;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (lightText != null) lightText.text = BigNumberFormatter.Format(gm.Data.light);
            if (incomeText != null) incomeText.text = BigNumberFormatter.Format(gm.IncomePerSecond()) + "/s";
            if (embersText != null) embersText.text = gm.Data.embers.ToString();
            if (elementPointsText != null) elementPointsText.text = gm.Data.elementPoints.ToString();
            if (sunText != null)
                sunText.text = (gm.IsGreatSun(gm.Data.sun) ? "GREAT SUN " : "Sun ") + gm.Data.sun;

            float left = 1f - gm.Progress;
            if (left > shownFill + 0.5f) shownFill = left;   // a new sun: snap back to full
            shownFill = Mathf.Lerp(shownFill, left, Time.deltaTime * fillSmoothing);
            if (healthFill != null) healthFill.fillAmount = shownFill;
            if (healthText != null) healthText.text = BigNumberFormatter.Format(gm.SunHealthLeft);

            if (toastTimer > 0)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0 && killToast != null) killToast.SetActive(false);
            }
        }

        void ShowOfflinePopup(GameManager gm)
        {
            if (offlinePopup == null) return;
            bool show = gm.LastOfflineEarnings > 0 && gm.LastOfflineSeconds > 60;
            offlinePopup.SetActive(show);
            if (show && offlineText != null)
            {
                int minutes = (int)(gm.LastOfflineSeconds / 60);
                string time = minutes >= 60 ? (minutes / 60) + "h " + (minutes % 60) + "m" : minutes + "m";
                bool capped = gm.LastOfflineSeconds >= gm.OfflineCapHours() * 3600 - 1;
                offlineText.text = "While you were away (" + time + ") the army gathered\n+" +
                                   BigNumberFormatter.Format(gm.LastOfflineEarnings) + " Light" +
                                   (capped ? "\nIdle time is full at " + gm.OfflineCapHours().ToString("0") + "h. Idle talents hold more." : "");
            }
        }

        void OnSunDevoured(int sun, bool great)
        {
            if (killToast == null) return;
            killToast.SetActive(true);
            toastTimer = toastSeconds;
            if (killToastText != null) killToastText.text = "Sun " + sun + " devoured  +1 Ember";
        }

        void OnTroopUnlocked(int troopIndex)
        {
            if (greatSunPopup == null) return;
            greatSunPopup.SetActive(true);
            if (greatSunText != null)
                greatSunText.text = (GameManager.Instance.IsGreatSun(GameManager.Instance.Troops[troopIndex].unlockAfterSuns) ? "A Great Sun falls.\n" : "The sky trembles.\n")
                                    + GameManager.Instance.Troops[troopIndex].displayName + " join the hunt.";
        }

        void OnChapterComplete()
        {
            if (chapterPopup != null) chapterPopup.SetActive(true);
        }

        /// <summary>Hook this to a "Close" button on any popup.</summary>
        public void ClosePopup(GameObject popup) { if (popup != null) popup.SetActive(false); }
    }
}

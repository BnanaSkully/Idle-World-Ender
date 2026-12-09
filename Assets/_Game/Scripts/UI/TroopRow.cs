using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldEnder
{
    /// <summary>
    /// One row in the troop shop. Make a prefab with an icon, name, count, cost, income and a Buy button.
    /// TroopShop creates one row per troop automatically.
    /// </summary>
    public class TroopRow : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text countText;
        [SerializeField] TMP_Text costText;
        [SerializeField] TMP_Text incomeText;
        [SerializeField] Button buyButton;
        [Tooltip("Shows the stars, e.g. \"★2\". Hidden at 0 stars.")]
        [SerializeField] TMP_Text starsText;
        [Tooltip("Appears at 250: resets the count for a star (x10 damage).")]
        [SerializeField] Button awakenButton;
        [Tooltip("Shown instead of the row until the troop unlocks, e.g. \"Unlocks at Great Sun 3\".")]
        [SerializeField] GameObject lockedCover;
        [SerializeField] TMP_Text lockedText;
        [Tooltip("Optional: dims the row when the player can't afford it.")]
        [SerializeField] CanvasGroup canvasGroup;

        int index = -1;

        public void Setup(int troopIndex)
        {
            index = troopIndex;
            var troop = GameManager.Instance.Troops[troopIndex];
            if (icon != null) { icon.sprite = troop.icon; icon.enabled = troop.icon != null; }
            if (nameText != null) nameText.text = troop.displayName;
            // Setup can run again on the same row (the upgrade panel reuses one row for any troop).
            if (buyButton != null) { buyButton.onClick.RemoveAllListeners(); buyButton.onClick.AddListener(() => GameManager.Instance.Buy(index)); }
            if (awakenButton != null) { awakenButton.onClick.RemoveAllListeners(); awakenButton.onClick.AddListener(() => GameManager.Instance.Awaken(index)); }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || index < 0) return;

            var troop = gm.Troops[index];
            bool affordable = gm.CanAfford(index);

            bool unlocked = gm.IsUnlocked(index);
            if (lockedCover != null) lockedCover.SetActive(!unlocked);
            if (!unlocked && lockedText != null)
                lockedText.text = "Unlocks after sun " + troop.unlockAfterSuns;
            if (countText != null) countText.text = gm.Count(index) + "/250";
            if (starsText != null)
            {
                int stars = gm.Stars(index);
                starsText.gameObject.SetActive(stars > 0);
                starsText.text = "\u2605" + stars;
            }
            if (awakenButton != null) awakenButton.gameObject.SetActive(gm.CanAwaken(index));
            if (costText != null) costText.text = BigNumberFormatter.Format(gm.Cost(index));
            if (incomeText != null)
                incomeText.text = troop.role == TroopRole.Support
                    ? "+" + Mathf.RoundToInt((float)(troop.supportBonusPerUnit * 100)) + "% to all"
                    : BigNumberFormatter.Format(gm.TroopIncome(index)) + "/s";
            if (buyButton != null) buyButton.interactable = affordable;
            if (canvasGroup != null) canvasGroup.alpha = (!unlocked || affordable) ? 1f : 0.6f;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldEnder
{
    /// <summary>The panel that opens when you tap a troop: header + five upgrade rows.</summary>
    public class TroopPanelView : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text incomeText;
        [SerializeField] UpgradeRow[] rows = new UpgradeRow[0];

        int troop = -1;

        public void Setup(int troopIndex)
        {
            troop = troopIndex;
            var t = GameManager.Instance.Troops[troopIndex];
            if (icon != null) { icon.sprite = t.icon; icon.enabled = t.icon != null; }
            if (nameText != null) nameText.text = t.displayName;
            foreach (var r in rows) if (r != null) r.Setup(troopIndex);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || troop < 0 || incomeText == null) return;
            var t = gm.Troops[troop];
            incomeText.text = t.role == TroopRole.Support
                ? "+" + Mathf.RoundToInt((float)(t.supportBonusPerUnit * 100 * gm.Count(troop))) + "% to all troops"
                : BigNumberFormatter.Format(gm.TroopIncome(troop)) + "/s";
        }
    }
}

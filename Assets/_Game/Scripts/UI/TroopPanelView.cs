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
        [Tooltip("Layout: rows stack under the header; the panel grows as rows are revealed.")]
        [SerializeField] float headerHeight = 160, rowStep = 104, bottomPadding = 24;

        int troop = -1;

        public void Setup(int troopIndex)
        {
            troop = troopIndex; shown = -1;
            var t = GameManager.Instance.Troops[troopIndex];
            if (icon != null) { icon.sprite = t.icon; icon.enabled = t.icon != null; }
            if (nameText != null) nameText.text = t.displayName;
            foreach (var r in rows) if (r != null) r.Setup(troopIndex);
            Layout(GameManager.Instance.RowsRevealed(troopIndex));
        }

        int shown = -1;
        void Layout(int count)
        {
            if (count == shown) return;
            shown = count;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                bool on = i < count;
                rows[i].gameObject.SetActive(on);
                var rt = (RectTransform)rows[i].transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -headerHeight - i * rowStep);
            }
            var me = (RectTransform)transform;
            me.sizeDelta = new Vector2(me.sizeDelta.x, headerHeight + count * rowStep + bottomPadding - (rowStep - 96));
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || troop < 0) return;
            Layout(gm.RowsRevealed(troop));
            if (incomeText == null) return;
            var t = gm.Troops[troop];
            incomeText.text = t.role == TroopRole.Support
                ? "+" + Mathf.RoundToInt((float)(t.supportBonusPerUnit * 100 * gm.Count(troop))) + "% to all troops"
                : BigNumberFormatter.Format(gm.TroopIncome(troop)) + "/s";
        }
    }
}

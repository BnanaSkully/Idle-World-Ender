using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldEnder
{
    /// <summary>One of the five upgrade lines in a troop's panel (tap a troop to open it).</summary>
    public class UpgradeRow : MonoBehaviour
    {
        public enum Kind { Recruit, Strength, Fury, Sunbite, Awaken }

        [SerializeField] Kind kind;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text infoText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text costText;
        [SerializeField] GameObject costIcon;
        [SerializeField] Button button;

        int troop = -1;

        public void Setup(int troopIndex)
        {
            troop = troopIndex;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
            Refresh();
        }

        void Press()
        {
            var gm = GameManager.Instance;
            if (gm == null || troop < 0) return;
            switch (kind)
            {
                case Kind.Recruit: gm.Buy(troop); break;
                case Kind.Awaken: gm.Awaken(troop); break;
                default: gm.BuyUpgrade(troop, ToUpgrade(kind)); break;
            }
            Refresh();
        }

        static GameManager.Upgrade ToUpgrade(Kind k) =>
            k == Kind.Strength ? GameManager.Upgrade.Strength : k == Kind.Fury ? GameManager.Upgrade.Fury : GameManager.Upgrade.Sunbite;

        void Update() => Refresh();

        void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || troop < 0) return;
            bool owned = gm.Count(troop) > 0;
            bool showCost = true; bool can; string cost = "", level, info;
            switch (kind)
            {
                case Kind.Recruit:
                    nameText.text = "Recruit";
                    info = "+1 unit. x2 damage at 10, 25, 50...";
                    level = gm.Count(troop) + "/250";
                    can = gm.CanAfford(troop);
                    if (gm.IsMaxed(troop)) { cost = "MAX"; showCost = false; } else cost = BigNumberFormatter.Format(gm.Cost(troop));
                    break;
                case Kind.Awaken:
                    nameText.text = "Awaken";
                    info = "Needs 250. x10 damage, count resets";
                    level = "Stars " + gm.Stars(troop) + "/5";
                    can = gm.CanAwaken(troop);
                    if (gm.AwakenMaxed(troop)) { cost = "MAX"; showCost = false; } else cost = BigNumberFormatter.Format(gm.AwakenCost(troop));
                    break;
                default:
                    var u = ToUpgrade(kind);
                    int l = gm.UpgradeLevel(troop, u);
                    nameText.text = kind.ToString();
                    info = kind == Kind.Strength ? "+25% damage per level"
                         : kind == Kind.Fury ? "Doubles this troop's damage"
                         : "Taps also deal +0.5% of its damage";
                    if (!owned) info = "Recruit one first";
                    level = "Lv " + l + "/" + gm.UpgradeMax(u);
                    can = gm.CanBuyUpgrade(troop, u);
                    if (gm.UpgradeMaxed(troop, u)) { cost = "MAX"; showCost = false; } else cost = BigNumberFormatter.Format(gm.UpgradeCost(troop, u));
                    break;
            }
            infoText.text = info; levelText.text = level; costText.text = cost;
            if (costIcon != null) costIcon.SetActive(showCost);
            button.interactable = can;
        }
    }
}

using TMPro;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// The screen is just the world until you ask for something:
    /// tap a troop to zoom in on it and show its upgrades, tap the ARMY tab for the full list,
    /// tap anywhere else to put it away again.
    /// </summary>
    public class ArmyPanels : MonoBehaviour
    {
        public static ArmyPanels Instance { get; private set; }

        [SerializeField] GameObject shopPanel;
        [SerializeField] GameObject detailPanel;
        [SerializeField] TroopRow detailRow;
        [SerializeField] TroopPanelView detailView;
        [SerializeField] TMP_Text detailFlavour;
        [SerializeField] CameraZoom zoom;

        public bool AnyOpen => (shopPanel != null && shopPanel.activeSelf) || (detailPanel != null && detailPanel.activeSelf);

        void Awake()
        {
            Instance = this;
            if (shopPanel != null) shopPanel.SetActive(false);
            if (detailPanel != null) detailPanel.SetActive(false);
        }

        public void ToggleShop()
        {
            bool open = shopPanel != null && !shopPanel.activeSelf;
            HideAll();
            if (open) shopPanel.SetActive(true);
        }

        public void ShowTroop(TroopUnit unit)
        {
            var gm = GameManager.Instance;
            if (gm == null || unit == null) return;
            if (shopPanel != null) shopPanel.SetActive(false);
            if (detailPanel != null) detailPanel.SetActive(true);
            if (detailRow != null) detailRow.Setup(unit.troopIndex);
            if (detailView != null) detailView.Setup(unit.troopIndex);
            if (detailFlavour != null) detailFlavour.text = gm.Troops[unit.troopIndex].flavourText;
            if (zoom != null) zoom.Focus(unit.focusPoint);
        }

        public void HideAll()
        {
            if (shopPanel != null) shopPanel.SetActive(false);
            if (detailPanel != null) detailPanel.SetActive(false);
            if (zoom != null) zoom.ClearFocus();
        }
    }
}

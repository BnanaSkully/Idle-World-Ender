using UnityEngine;
using UnityEngine.EventSystems;

namespace WorldEnder
{
    /// <summary>
    /// Full-screen invisible UI Image behind everything else.
    /// Tap a troop: open its upgrades. Tap while a panel is open: close it. Otherwise: hit the sun for Light.
    /// </summary>
    public class TapArea : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            var panels = ArmyPanels.Instance;
            var cam = Camera.main;
            if (cam != null && panels != null)
            {
                var ray = cam.ScreenPointToRay(eventData.position);
                if (Physics.Raycast(ray, out var hit, 200f))
                {
                    var unit = hit.collider.GetComponentInParent<TroopUnit>();
                    if (unit != null) { panels.ShowTroop(unit); return; }
                }
                if (panels.AnyOpen) { panels.HideAll(); return; }
            }
            if (GameManager.Instance != null) GameManager.Instance.Tap();
        }
    }
}

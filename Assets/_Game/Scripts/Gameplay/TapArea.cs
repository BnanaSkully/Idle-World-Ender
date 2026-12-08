using UnityEngine;
using UnityEngine.EventSystems;

namespace WorldEnder
{
    /// <summary>
    /// Put on a full-screen, invisible UI Image (alpha 0, "Raycast Target" ticked) placed BEHIND the shop panel.
    /// Every tap on it earns Light. Works with both the old and new Unity input systems.
    /// </summary>
    public class TapArea : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            if (GameManager.Instance != null) GameManager.Instance.Tap();
        }
    }
}

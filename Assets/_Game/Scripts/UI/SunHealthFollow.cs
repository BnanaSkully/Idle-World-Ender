using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Keeps the sun's name and health bar tucked just under the sun, like a boss bar,
    /// following it as the sun shrinks and the camera zooms. Put on a RectTransform in an Overlay canvas.
    /// </summary>
    public class SunHealthFollow : MonoBehaviour
    {
        [SerializeField] Transform sun;
        [Tooltip("Radius of the sun's ball in the sprite, in world units at scale 1 (rays not included).")]
        [SerializeField] float ballRadius = 3.9f;
        [SerializeField] float gapPixels = 6f;

        RectTransform rt;
        CanvasGroup group;
        Camera cam;

        void Awake() { rt = (RectTransform)transform; }

        void LateUpdate()
        {
            if (sun == null) return;
            // Out of the way while a troop's upgrades are open (the camera is zoomed on that troop).
            if (group == null) { group = GetComponent<CanvasGroup>(); if (group == null) group = gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; }
            bool hide = ArmyPanels.Instance != null && ArmyPanels.Instance.AnyOpen;
            group.alpha = Mathf.MoveTowards(group.alpha, hide ? 0f : 1f, Time.unscaledDeltaTime * 6f);
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 bottom = sun.position + Vector3.down * ballRadius * sun.lossyScale.y;
            // Anchor to the point in viewport space so it works at any resolution or canvas mode.
            Vector3 vp = cam.WorldToViewportPoint(bottom);
            rt.anchorMin = rt.anchorMax = new Vector2(vp.x, vp.y);
            rt.anchoredPosition = new Vector2(0, -gapPixels);
        }
    }
}

using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Starts zoomed in on the sun and the first pair of troops, and zooms out one row at a time
    /// as more troops unlock. The top of the view (just under the sun's health bar) stays put.
    /// Focus() swoops in on one troop (when its upgrades are open); ClearFocus() goes back.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraZoom : MonoBehaviour
    {
        [SerializeField] float minSize = 9.0f; // wide enough for all three columns at the start
        [SerializeField] float maxSize = 12.6f;
        [Tooltip("World height that stays pinned to the top of the play area.")]
        [SerializeField] float topY = 7.07f;
        [Tooltip("How far up the screen that point sits, as a fraction of the camera's size.")]
        [SerializeField] float topFraction = 0.79f;
        [SerializeField] int rows = 5;
        [SerializeField] float zoomSpeed = 1.5f;

        [Header("Sköll stands on the tab bar")]
        [SerializeField] Transform bottomAnchor;
        [Tooltip("Bottom of the play area as a fraction of the camera's size from its centre (negative = below).")]
        [SerializeField] float bottomFraction = -0.817f;
        [SerializeField] float bottomOffset = 0.2f;

        [Header("Focus on one troop")]
        [SerializeField] float focusSize = 4.6f;
        [Tooltip("Height on screen (0 bottom, 1 top) where the focused troop sits, above the upgrade panel.")]
        [SerializeField] float focusScreenY = 0.64f;
        [SerializeField] float worldHalfWidth = 5.7f;
        [SerializeField] float focusSmooth = 6f;

        [Header("Screen shapes")]
        [Tooltip("Width/height the layout was designed for (9:16). Taller phones (20:9) zoom out so the columns still fit; wider screens show extra sky at the sides.")]
        [SerializeField] float designAspect = 0.5625f;

        Camera cam;
        float baseSize;

        // >1 on screens narrower than 9:16: keep the same world width visible.
        float AspectFix => cam == null ? 1f : Mathf.Max(1f, designAspect / Mathf.Max(0.1f, cam.aspect));
        bool focused;
        Vector3 focusPoint;

        void Start()
        {
            cam = GetComponent<Camera>();
            Snap();
        }

        /// <summary>Jump straight to the resting view (also used by the screenshot tool after changing aspect).</summary>
        public void Snap()
        {
            if (cam == null) cam = GetComponent<Camera>();
            baseSize = TargetSize();
            cam.orthographicSize = focused ? focusSize * AspectFix : baseSize;
            transform.position = focused ? FocusPos(focusSize * AspectFix) : new Vector3(0, BaseY(baseSize), transform.position.z);
            PlaceAnchor();
        }

        Vector3 FocusPos(float size)
        {
            float halfW = size * cam.aspect;
            float lim = Mathf.Max(0f, worldHalfWidth - halfW);
            float x = Mathf.Clamp(focusPoint.x, -lim, lim);
            float y = focusPoint.y - (2f * focusScreenY - 1f) * size;
            return new Vector3(x, y, transform.position.z);
        }

        public void Focus(Vector3 point) { focused = true; focusPoint = point; }
        public void ClearFocus() { focused = false; }

        [Tooltip("Space kept under the lowest troop's focus point (its island and a little sky).")]
        [SerializeField] float marginBelow = 2.0f;

        // Frame only what's on screen: zoom out just far enough to show the lowest troop you own.
        float TargetSize()
        {
            float lowest = float.MaxValue;
            foreach (var u in TroopUnit.Visible) if (u != null) lowest = Mathf.Min(lowest, u.focusPoint.y);
            if (lowest == float.MaxValue) return minSize * AspectFix;
            float needBottom = lowest - marginBelow;
            float span = topFraction - bottomFraction; // play area height as a multiple of size
            return Mathf.Clamp((topY - needBottom) / span, minSize, maxSize) * AspectFix;
        }

        float BaseY(float size) => topY - topFraction * size;

        void LateUpdate()
        {
            baseSize = Mathf.MoveTowards(baseSize, TargetSize(), Time.deltaTime * zoomSpeed);

            float size; Vector3 pos;
            if (focused)
            {
                size = focusSize * AspectFix;
                pos = FocusPos(size);
            }
            else
            {
                size = baseSize;
                pos = new Vector3(0, BaseY(baseSize), transform.position.z);
            }
            float k = 1f - Mathf.Exp(-focusSmooth * Time.deltaTime);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, k);
            transform.position = Vector3.Lerp(transform.position, pos, k);
            PlaceAnchor();
        }

        // Sköll follows the resting view, not the focus swoop, so he stays where he stands.
        void PlaceAnchor()
        {
            if (bottomAnchor == null) return;
            var a = bottomAnchor.position;
            a.y = BaseY(baseSize) + bottomFraction * baseSize + bottomOffset;
            bottomAnchor.position = a;
        }
    }
}

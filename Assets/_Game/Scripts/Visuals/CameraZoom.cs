using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Starts zoomed in on the sun and the first pair of troops, and zooms out one row at a time
    /// as more troops unlock. The top of the view (just under the sun's health bar) stays put.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraZoom : MonoBehaviour
    {
        [SerializeField] float minSize = 7.2f;
        [SerializeField] float maxSize = 9.6f;
        [Tooltip("World height that stays pinned to the top of the play area.")]
        [SerializeField] float topY = 7.07f;
        [Tooltip("How far up the screen that point sits, as a fraction of the camera's size.")]
        [SerializeField] float topFraction = 0.736f;
        [SerializeField] int rows = 5;
        [SerializeField] float zoomSpeed = 1.5f;
        [Tooltip("Kept standing on the bottom edge of the play area (just above the shop panel), e.g. Sköll.")]
        [SerializeField] Transform bottomAnchor;
        [Tooltip("Where the bottom of the play area sits, as a fraction of the camera's size above its centre.")]
        [SerializeField] float bottomFraction = 0.1f;
        [SerializeField] float bottomOffset = 0.1f;

        Camera cam;
        float size;

        void Start()
        {
            cam = GetComponent<Camera>();
            size = TargetSize();
            Apply();
        }

        float TargetSize()
        {
            var gm = GameManager.Instance;
            if (gm == null) return maxSize;
            int unlocked = 0;
            for (int i = 0; i < gm.Troops.Length; i++) if (gm.IsUnlocked(i)) unlocked++;
            int r = Mathf.Clamp((unlocked + 1) / 2, 1, rows);
            return Mathf.Lerp(minSize, maxSize, rows <= 1 ? 1f : (r - 1) / (float)(rows - 1));
        }

        void LateUpdate()
        {
            size = Mathf.MoveTowards(size, TargetSize(), Time.deltaTime * zoomSpeed);
            Apply();
        }

        void Apply()
        {
            cam.orthographicSize = size;
            var p = transform.position;
            p.y = topY - topFraction * size;
            transform.position = p;
            if (bottomAnchor != null)
            {
                var a = bottomAnchor.position;
                a.y = p.y + bottomFraction * size + bottomOffset;
                bottomAnchor.position = a;
            }
        }
    }
}

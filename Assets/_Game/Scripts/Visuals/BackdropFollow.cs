using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Pins the painted sky to the screen: it moves and scales with the camera,
    /// so the mountains always sit along the bottom however far the army has zoomed out.
    /// </summary>
    public class BackdropFollow : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [Tooltip("Camera size the backdrop was laid out for.")]
        [SerializeField] float refSize = 9.6f;
        Vector3 baseScale, offset;
        float baseWidth;

        void Start()
        {
            if (cam == null) cam = Camera.main;
            baseScale = transform.localScale;
            // Laid out for a camera at y=0 with size refSize.
            offset = transform.position;
            var sr = GetComponent<SpriteRenderer>();
            baseWidth = sr != null ? sr.bounds.size.x : 0f;
        }

        public void Apply() => LateUpdate();

        void LateUpdate()
        {
            if (cam == null) return;
            float k = cam.orthographicSize / refSize;
            // Wide screens (tablets): grow until the sky covers the full width too.
            if (baseWidth > 0f) k = Mathf.Max(k, 2f * cam.orthographicSize * cam.aspect / baseWidth * 1.02f);
            transform.localScale = baseScale * k;
            var c = cam.transform.position;
            transform.position = new Vector3(c.x + offset.x * k, c.y + offset.y * k, offset.z);
        }
    }
}

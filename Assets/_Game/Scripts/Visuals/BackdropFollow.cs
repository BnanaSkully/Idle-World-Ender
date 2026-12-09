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

        void Start()
        {
            if (cam == null) cam = Camera.main;
            baseScale = transform.localScale;
            // Laid out for a camera at y=0 with size refSize.
            offset = transform.position;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float k = cam.orthographicSize / refSize;
            transform.localScale = baseScale * k;
            var c = cam.transform.position;
            transform.position = new Vector3(c.x + offset.x * k, c.y + offset.y * k, offset.z);
        }
    }
}

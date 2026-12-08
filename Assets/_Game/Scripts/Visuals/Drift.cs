using UnityEngine;

namespace WorldEnder
{
    /// <summary>Slides an object sideways forever and wraps it round. For clouds.</summary>
    public class Drift : MonoBehaviour
    {
        [SerializeField] float speed = 0.2f;
        [SerializeField] float wrapX = 9f;

        void Update()
        {
            var p = transform.localPosition;
            p.x += speed * Time.deltaTime;
            if (p.x > wrapX) p.x = -wrapX;
            if (p.x < -wrapX) p.x = wrapX;
            transform.localPosition = p;
        }
    }
}

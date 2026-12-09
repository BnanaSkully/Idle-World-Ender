using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Keeps a 2D character alive: a slow breathing squash-and-stretch from the feet,
    /// each one a little out of step with the others.
    /// </summary>
    public class IdleBob : MonoBehaviour
    {
        [SerializeField] float amount = 0.035f;
        [SerializeField] float speed = 2.2f;
        Vector3 baseScale;
        float phase, rate;

        void OnEnable()
        {
            if (baseScale == Vector3.zero) baseScale = transform.localScale;
            phase = Random.value * 10f;
            rate = speed * Random.Range(0.85f, 1.15f);
        }

        void Update()
        {
            float s = Mathf.Sin(Time.time * rate + phase) * amount;
            transform.localScale = new Vector3(baseScale.x * (1f - s * 0.5f), baseScale.y * (1f + s), baseScale.z);
        }
    }
}

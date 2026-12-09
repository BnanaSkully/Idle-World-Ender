using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// The sun: a painted ball that grows, crossfades gold -> orange -> red -> ember as the gap closes,
    /// with a living corona around it. The sun never drops below the mountains; it only gets bigger.
    ///
    /// Set up as children of the Sun object (all centred, same scale):
    ///   Ball A, Ball B     two SpriteRenderers; this script crossfades between them (any sprite, it sets them)
    ///   Corona A, Corona B two SpriteRenderers behind the balls, using the Glow Additive material; they turn
    ///                      slowly in opposite directions and pulse, so the painted corona looks alive
    ///   Flares             a Particle System behind the ball (add it in Unity); its emission rate rises with progress
    ///   Glow               optional soft halo sprite, Glow Additive material
    /// </summary>
    public class SunController : MonoBehaviour
    {
        [Header("Ball (sun_1_gold_ball ... sun_4_ember_ball)")]
        [SerializeField] SpriteRenderer ballA;
        [SerializeField] SpriteRenderer ballB;
        [SerializeField] Sprite[] balls = new Sprite[4];

        [Header("Corona (sun_1_gold_corona ... sun_4_ember_corona)")]
        [SerializeField] SpriteRenderer coronaA;
        [SerializeField] SpriteRenderer coronaB;
        [SerializeField] Sprite[] coronas = new Sprite[4];
        [SerializeField] float coronaSpinDegreesPerSecond = 4f;
        [SerializeField] float coronaPulse = 0.04f;

        [Header("Size (sun stays in the sky band)")]
        [SerializeField] float startScale = 0.6f;
        [Tooltip("Keep this small enough that the sun's bottom edge never reaches the mountain peaks.")]
        [SerializeField] float maxScale = 1.8f;
        [SerializeField] float pulseAmount = 0.015f;
        [SerializeField] float pulseSpeed = 1.5f;

        [Header("Flares (optional)")]
        [SerializeField] ParticleSystem flares;
        [SerializeField] float flaresPerSecondAtStart = 0.5f;
        [SerializeField] float flaresPerSecondAtEnd = 6f;

        [Header("Glow (optional)")]
        [SerializeField] SpriteRenderer sunGlow;
        [SerializeField] Color startColor = new Color(1f, 0.85f, 0.45f, 0.5f);
        [SerializeField] Color endColor = new Color(1f, 0.25f, 0.1f, 1f);
        [SerializeField] float glowExtraScale = 0.6f;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            float p = gm.Progress;
            float eased = p * p; // grows slowly at first, then rushes up as you close in

            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            // Starts big and shrinks as its health drops (maxScale is the size at the kill).
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, maxScale, p) * pulse;

            // Which two states we are between, and how far: progress 0..1 spread across the 4 paintings.
            int last = Mathf.Max(1, balls.Length - 1);
            float stage = p * last;
            int from = Mathf.Min(Mathf.FloorToInt(stage), last - 1);
            float blend = Mathf.Clamp01(stage - from);

            Crossfade(ballA, ballB, balls, from, blend, 1f);
            Crossfade(coronaA, coronaB, coronas, from, blend, 1f);

            float spin = Time.time * coronaSpinDegreesPerSecond;
            float cPulse = 1f + Mathf.Sin(Time.time * 0.9f) * coronaPulse;
            if (coronaA != null) { coronaA.transform.localRotation = Quaternion.Euler(0f, 0f, spin); coronaA.transform.localScale = Vector3.one * cPulse; }
            if (coronaB != null) { coronaB.transform.localRotation = Quaternion.Euler(0f, 0f, -spin * 0.7f); coronaB.transform.localScale = Vector3.one * (2f - cPulse); }

            if (flares != null)
            {
                var emission = flares.emission;
                emission.rateOverTime = Mathf.Lerp(flaresPerSecondAtStart, flaresPerSecondAtEnd, eased);
            }

            if (sunGlow != null)
            {
                sunGlow.color = Color.Lerp(startColor, endColor, eased);
                sunGlow.transform.localScale = Vector3.one * (1f + glowExtraScale * eased);
            }
        }

        // A shows the earlier painting at full strength; B fades the next one in on top.
        static void Crossfade(SpriteRenderer a, SpriteRenderer b, Sprite[] sprites, int from, float blend, float alpha)
        {
            if (sprites == null || sprites.Length == 0) return;
            int to = Mathf.Min(from + 1, sprites.Length - 1);
            if (a != null) { a.sprite = sprites[from]; SetAlpha(a, alpha); }
            if (b != null) { b.sprite = sprites[to]; SetAlpha(b, alpha * blend); }
        }

        static void SetAlpha(SpriteRenderer r, float alpha)
        {
            Color c = r.color; c.a = alpha; r.color = c;
        }
    }
}

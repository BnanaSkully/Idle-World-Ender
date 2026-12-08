using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Shifts the whole scene's mood as the gap closes: rims turn from gold to blood-red and burn brighter,
    /// the back of the army sinks into a warmer haze, and the three phase backgrounds cross-fade.
    /// Put ONE on any object in the scene (the GameManager object is fine).
    /// </summary>
    public class PhaseLighting : MonoBehaviour
    {
        [Header("Rim light on every silhouette")]
        [Tooltip("Left = hunt just began, right = sun in reach.")]
        [SerializeField] Gradient sunColour = DefaultSunGradient();
        [SerializeField, Range(0f, 1f)] float sunTint = 0.3f;
        [Tooltip("Extra rim brightness at full progress. 1 = twice as bright.")]
        [SerializeField] float maxRimBoost = 1.2f;

        [Header("Haze behind the army")]
        [SerializeField] Gradient fogColour = DefaultFogGradient();
        [SerializeField, Range(0f, 1f)] float fogAmount = 0.5f;

        [Header("Backgrounds (optional): phase 1, 2, 3, stacked at the same spot")]
        [SerializeField] SpriteRenderer[] phaseBackgrounds = new SpriteRenderer[0];
        [Tooltip("Progress at which phase 2 and phase 3 are fully faded in.")]
        [SerializeField] float[] phaseAt = { 0.45f, 0.85f };
        [SerializeField] float fadeWidth = 0.1f;

        static readonly int SunColorId = Shader.PropertyToID("_WE_SunColor");
        static readonly int SunTintId = Shader.PropertyToID("_WE_SunTint");
        static readonly int RimBoostId = Shader.PropertyToID("_WE_RimBoost");
        static readonly int FogColorId = Shader.PropertyToID("_WE_FogColor");
        static readonly int FogAmountId = Shader.PropertyToID("_WE_FogAmount");

        void Update()
        {
            float p = GameManager.Instance != null ? GameManager.Instance.Progress : 0f;
            Apply(p);
        }

        void OnDisable() => Apply(0f);

        void Apply(float p)
        {
            Shader.SetGlobalColor(SunColorId, sunColour.Evaluate(p));
            Shader.SetGlobalFloat(SunTintId, sunTint);
            Shader.SetGlobalFloat(RimBoostId, maxRimBoost * p * p);
            Shader.SetGlobalColor(FogColorId, fogColour.Evaluate(p));
            Shader.SetGlobalFloat(FogAmountId, fogAmount);

            // Each later background fades in over the one before it.
            for (int i = 1; i < phaseBackgrounds.Length && i - 1 < phaseAt.Length; i++)
            {
                if (phaseBackgrounds[i] == null) continue;
                float a = Mathf.Clamp01((p - (phaseAt[i - 1] - fadeWidth)) / fadeWidth);
                Color c = phaseBackgrounds[i].color;
                c.a = a;
                phaseBackgrounds[i].color = c;
            }
        }

        static Gradient DefaultSunGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.85f, 0.55f), 0f),
                        new GradientColorKey(new Color(1f, 0.55f, 0.25f), 0.5f),
                        new GradientColorKey(new Color(1f, 0.2f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        static Gradient DefaultFogGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.16f, 0.14f, 0.16f), 0f),
                        new GradientColorKey(new Color(0.25f, 0.1f, 0.06f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}

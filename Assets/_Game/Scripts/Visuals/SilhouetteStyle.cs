using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Colours one model's rim by its element and fades it by how far back it stands.
    /// Put on the root of each troop or wolf prefab whose meshes use the "World Ender/Silhouette" material.
    /// All troops can share ONE material; this script gives each its own colour without copying materials.
    /// </summary>
    [ExecuteAlways]
    public class SilhouetteStyle : MonoBehaviour
    {
        [SerializeField] Element element = Element.None;
        [Tooltip("0 = front of the army, 1 = far back (dimmer rim, more haze).")]
        [SerializeField, Range(0f, 1f)] float depth = 0f;
        [Tooltip("Tick to use the colour below instead of the element's colour (for Sköll, for example).")]
        [SerializeField] bool useCustomRim = false;
        [SerializeField, ColorUsage(false, true)] Color customRim = new Color(2.0f, 1.4f, 0.6f);

        static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        static readonly int DepthId = Shader.PropertyToID("_Depth");
        static readonly int RainbowId = Shader.PropertyToID("_Rainbow");

        MaterialPropertyBlock block;

        public Element Element => element;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        /// <summary>Change the look from code, e.g. when spawning troops at random depths.</summary>
        public void Set(Element newElement, float newDepth)
        {
            element = newElement;
            depth = Mathf.Clamp01(newDepth);
            Apply();
        }

        public void Apply()
        {
            if (block == null) block = new MaterialPropertyBlock();
            Color rim = useCustomRim ? customRim : ElementPalette.Rim(element);
            float rainbow = (!useCustomRim && element == Element.Bifrost) ? 1f : 0f;

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material m = r.sharedMaterial;
                if (m == null || !m.HasProperty(RimColorId)) continue; // skips eyes, glows and anything else
                r.GetPropertyBlock(block);
                block.SetColor(RimColorId, rim);
                block.SetFloat(DepthId, depth);
                block.SetFloat(RainbowId, rainbow);
                r.SetPropertyBlock(block);
            }
        }
    }
}

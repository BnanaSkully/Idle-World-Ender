using UnityEngine;

namespace WorldEnder
{
    /// <summary>Rim colours per element. HDR values above 1 glow brighter. Tweak here to restyle every troop at once.</summary>
    public static class ElementPalette
    {
        public static Color Rim(Element element)
        {
            switch (element)
            {
                case Element.Frost:   return new Color(0.9f, 1.6f, 2.2f);  // ice blue
                case Element.Fire:    return new Color(2.4f, 0.9f, 0.2f);  // forge orange
                case Element.Bifrost: return new Color(0.9f, 1.4f, 2.3f);  // fallback; the shader paints the cyan-violet shimmer
                case Element.Rot:     return new Color(0.9f, 1.8f, 0.5f);  // sickly green (v1.1)
                default:              return new Color(2.0f, 1.4f, 0.6f);  // sunlight gold
            }
        }
    }
}

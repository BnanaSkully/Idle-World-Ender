using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Shrinks this RectTransform to the phone's safe area, so the HUD stays clear of notches,
    /// punch-hole cameras and rounded corners. Put HUD elements inside it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        Vector2Int lastScreen;

        void OnEnable() => Apply();
        void Update() { if (Screen.safeArea != last || lastScreen.x != Screen.width || lastScreen.y != Screen.height) Apply(); }

        void Apply()
        {
            var r = Screen.safeArea; last = r; lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            rt.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}

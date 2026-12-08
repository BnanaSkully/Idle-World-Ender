using UnityEngine;
using UnityEngine.EventSystems;

namespace WorldEnder
{
    /// <summary>
    /// One flare: a UI Image that arcs across the sky. Tap it to catch it.
    /// Gold flares give Light; red Wrath Flares (from sun 28) cost Light.
    /// Spawned by FlareSpawner; you only need a prefab with an Image and this script.
    /// </summary>
    public class Flare : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] float lifetime = 6f;
        [SerializeField] float arcHeight = 120f;

        RectTransform rect;
        Vector2 start, end;
        float age;
        bool isWrath;
        FlareSpawner spawner;

        public bool IsWrath => isWrath;

        public void Launch(FlareSpawner owner, Vector2 from, Vector2 to, bool wrath)
        {
            spawner = owner;
            start = from;
            end = to;
            isWrath = wrath;
            rect = (RectTransform)transform;
            rect.anchoredPosition = from;
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / lifetime;
            if (t >= 1f) { Destroy(gameObject); return; } // missed it

            Vector2 pos = Vector2.Lerp(start, end, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
            rect.anchoredPosition = pos;

            // Fade out over the last 20% of its life.
            var group = GetComponent<CanvasGroup>();
            if (group != null) group.alpha = t > 0.8f ? (1f - t) / 0.2f : 1f;
        }

        public void OnPointerClick(PointerEventData eventData) => Catch();

        public void Catch()
        {
            if (spawner != null) spawner.OnFlareCaught(this);
            Destroy(gameObject);
        }
    }
}

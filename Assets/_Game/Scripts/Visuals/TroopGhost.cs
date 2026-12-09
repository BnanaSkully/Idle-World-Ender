using TMPro;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// The next troop you can buy shows as a dark silhouette on a faded island with a "+" bubble over it.
    /// Tap it to open its panel and buy the first one; then it turns into the real thing.
    /// ArmyView switches this on and off.
    /// </summary>
    public class TroopGhost : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] bodies = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer[] platforms = new SpriteRenderer[0];
        [SerializeField] GameObject plus;
        [Tooltip("Light price of the first one, under the + bubble.")]
        [SerializeField] GameObject price;
        [SerializeField] TMP_Text priceText;
        [SerializeField] int troopIndex;
        [SerializeField] Color bodyGhost = new Color(0.14f, 0.08f, 0.22f, 0.7f);
        [SerializeField] Color platformGhost = new Color(1f, 1f, 1f, 0.5f);

        bool? ghost;
        Vector3 plusBase;

        void Awake()
        {
            if (plus != null) plusBase = plus.transform.localPosition;
            // Outline set at runtime: setting it in the editor builder leaks a material instance.
            if (priceText != null) { priceText.outlineWidth = 0.28f; priceText.outlineColor = new Color32(52, 30, 16, 255); }
        }

        public void SetGhost(bool on)
        {
            if (ghost == on) return;
            ghost = on;
            foreach (var b in bodies) if (b != null) b.color = on ? bodyGhost : Color.white;
            foreach (var p in platforms) if (p != null) p.color = on ? platformGhost : Color.white;
            if (plus != null) plus.SetActive(on);
            if (price != null) price.SetActive(on);
        }

        void Update()
        {
            if (plus != null && plus.activeSelf)
                plus.transform.localPosition = plusBase + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.08f);
            var gm = GameManager.Instance;
            if (priceText != null && price != null && price.activeSelf && gm != null)
            {
                priceText.text = BigNumberFormatter.Format(gm.Cost(troopIndex));
                priceText.color = gm.Data.light >= gm.Cost(troopIndex) ? Color.white : new Color(1f, 0.72f, 0.72f);
            }
        }
    }
}

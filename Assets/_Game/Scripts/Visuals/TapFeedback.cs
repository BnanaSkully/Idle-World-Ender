using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WorldEnder
{
    /// <summary>
    /// Juice for taps and kills: a floating "+12" where you tapped, a small punch on the sun,
    /// and a bigger flash when a sun is devoured. Put on the UI canvas.
    /// </summary>
    public class TapFeedback : MonoBehaviour
    {
        [SerializeField] TMP_Text popupPrefab;
        [SerializeField] RectTransform popupParent;
        [SerializeField] Transform sun;
        [SerializeField] float punch = 0.06f;
        [SerializeField] CanvasGroup killFlash;

        float punchTimer, flashTimer;
        Vector3 sunBase = Vector3.one;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Tapped += OnTapped;
            gm.SunDevoured += OnDevoured;
            if (killFlash != null) killFlash.alpha = 0;
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Tapped -= OnTapped;
            gm.SunDevoured -= OnDevoured;
        }

        void OnTapped(double value)
        {
            punchTimer = 0.12f;
            if (popupPrefab == null || popupParent == null) return;
            Vector2 screen = Pointer.current != null ? Pointer.current.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(popupParent, screen, null, out var local);
            var t = Instantiate(popupPrefab, popupParent);
            t.text = "+" + BigNumberFormatter.Format(value);
            t.rectTransform.anchoredPosition = local + new Vector2(Random.Range(-30f, 30f), 40f);
            t.gameObject.AddComponent<FloatUp>();
        }

        void OnDevoured(int sun, bool great) { flashTimer = great ? 0.9f : 0.5f; }

        void LateUpdate()
        {
            if (sun != null && punchTimer > 0)
            {
                punchTimer -= Time.deltaTime;
                sun.localScale *= 1f + punch * Mathf.Clamp01(punchTimer / 0.12f);
            }
            if (killFlash != null)
            {
                flashTimer = Mathf.Max(0, flashTimer - Time.deltaTime);
                killFlash.alpha = Mathf.Clamp01(flashTimer * 1.2f);
            }
        }

        class FloatUp : MonoBehaviour
        {
            float age;
            TMP_Text text;
            void Awake() { text = GetComponent<TMP_Text>(); }
            void Update()
            {
                age += Time.deltaTime;
                ((RectTransform)transform).anchoredPosition += Vector2.up * 220f * Time.deltaTime;
                var c = text.color; c.a = 1f - age / 0.9f; text.color = c;
                if (age > 0.9f) Destroy(gameObject);
            }
        }
    }
}

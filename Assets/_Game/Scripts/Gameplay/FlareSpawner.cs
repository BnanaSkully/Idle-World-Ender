using System;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Sends flares across the sky every so often. Put on a full-screen RectTransform inside the UI canvas
    /// (above the tap area, below the shop panel).
    /// </summary>
    public class FlareSpawner : MonoBehaviour
    {
        [SerializeField] Flare goldFlarePrefab;
        [SerializeField] Flare wrathFlarePrefab;

        [Header("Timing")]
        [SerializeField] float minInterval = 40f;
        [SerializeField] float maxInterval = 80f;

        [Header("Rewards")]
        [Tooltip("A gold flare is worth this many seconds of current income.")]
        [SerializeField] double goldSecondsOfIncome = 30;
        [Tooltip("Minimum reward early on, as a number of taps.")]
        [SerializeField] double goldMinimumTaps = 25;
        [Tooltip("A Wrath Flare costs this many seconds of current income.")]
        [SerializeField] double wrathSecondsOfIncome = 30;

        [Header("Wrath Flares")]
        [Tooltip("Wrath Flares start appearing from this sun.")]
        [SerializeField] int wrathFromSun = 28;
        [SerializeField, Range(0f, 1f)] float wrathChance = 0.3f;

        [Header("Auto-Catch (skill tree)")]
        [SerializeField] float autoCatchDelay = 1f;

        public event Action<bool, double> FlareCaught; // (wasWrath, amount) for effects and sounds

        RectTransform area;
        float timer;

        void Awake()
        {
            area = (RectTransform)transform;
            timer = UnityEngine.Random.Range(minInterval, maxInterval);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            timer -= Time.deltaTime;
            if (timer > 0) return;
            timer = UnityEngine.Random.Range(minInterval, maxInterval);
            Spawn(gm);
        }

        void Spawn(GameManager gm)
        {
            bool wrath = gm.Data.sun >= wrathFromSun && UnityEngine.Random.value < wrathChance;
            Flare prefab = wrath ? wrathFlarePrefab : goldFlarePrefab;
            if (prefab == null) return;

            Flare flare = Instantiate(prefab, area);
            Rect r = area.rect;
            bool leftToRight = UnityEngine.Random.value < 0.5f;
            float y = UnityEngine.Random.Range(r.yMax * 0.1f, r.yMax * 0.6f); // upper half of the screen, in the sky
            Vector2 from = new Vector2(leftToRight ? r.xMin : r.xMax, y);
            Vector2 to = new Vector2(leftToRight ? r.xMax : r.xMin, y - UnityEngine.Random.Range(0f, r.height * 0.15f));
            flare.Launch(this, from, to, wrath);

            if (!wrath && gm.Data.autoCatchFlares) Invoke(nameof(AutoCatchNewest), autoCatchDelay);
        }

        void AutoCatchNewest()
        {
            // Catch the newest gold flare still on screen; Auto-Catch always ignores Wrath Flares.
            for (int i = area.childCount - 1; i >= 0; i--)
            {
                var flare = area.GetChild(i).GetComponent<Flare>();
                if (flare != null && !flare.IsWrath) { flare.Catch(); return; }
            }
        }

        public void OnFlareCaught(Flare flare)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            double income = gm.IncomePerSecond();
            if (flare.IsWrath)
            {
                double loss = income * wrathSecondsOfIncome;
                gm.LoseLight(loss);
                FlareCaught?.Invoke(true, loss);
            }
            else
            {
                double gain = Math.Max(income * goldSecondsOfIncome, gm.TapValue * goldMinimumTaps);
                gm.AddLight(gain);
                FlareCaught?.Invoke(false, gain);
            }
        }
    }
}

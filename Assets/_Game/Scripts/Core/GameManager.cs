using System;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// The heart of the game, Space Clicker style.
    /// Troops deal damage to the sun every second; every point of damage is also Light to spend.
    /// When a sun dies you keep everything: you get bonus Light, 1 Ember and element points,
    /// and the next sun rises with more health. Every 7th sun is a Great Sun and unlocks a troop.
    /// Sun 70 ends chapter 1; after it the suns get much tougher (the wall).
    /// Suns only die while the game is open: time away earns Light, never kills.
    /// Put ONE of these on an empty GameObject called "GameManager" in the scene.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Troops, in shop order")]
        [SerializeField] TroopData[] troops = new TroopData[0];

        [Header("Sun health")]
        [Tooltip("Health of sun L = exp(a*L^3 + b*L^2 + c*L + d - earlyDip*exp(-(L-1)/earlyLength)). Fitted by the balance sim " +
                 "for a ~9 day chapter with kills only while playing and the idle talents bought along the way " +
                 "(9 Dec refit with troop upgrades: sun 1 = 10.6k, sun 7 = 917k, sun 14 = 60M, sun 35 = 703B, sun 70 = 2.8e17).")]
        [SerializeField] double healthA = 4.73023927e-05;
        [SerializeField] double healthB = -6.93035572e-03;
        [SerializeField] double healthC = 6.90093440e-01; // +0.01 (9 Dec rebalance for troop upgrades: sun 70 x2 health)
        [SerializeField] double healthD = 9.58983924e+00; // -0.01 so sun 1 is unchanged
        [Tooltip("Makes the first few suns softer so the first kill comes at about 2 minutes.")]
        [SerializeField] double healthEarlyDip = 1.0;
        [SerializeField] double healthEarlyLength = 6;
        [SerializeField] int chapterEndSun = 70;
        [Tooltip("Suns after the chapter end have this much more health: the wall until chapter 2.")]
        [SerializeField] double wallMultiplier = 30;
        [SerializeField] int greatSunEvery = 7;

        [Header("Kill rewards")]
        [Tooltip("Bonus Light when a sun dies, as a share of its health.")]
        [SerializeField] double killBonusShare = 0.3;
        [SerializeField] int embersPerKill = 1;
        [SerializeField] int elementPointsPerKill = 10;

        [Header("Multipliers")]
        [Tooltip("Every Ember ever earned multiplies all damage by this (compounding). 1.06^70 = x59.")]
        [SerializeField] double emberMultiplier = 1.06;
        [Tooltip("Every element point ever earned adds this. 0.01 = +1%.")]
        [SerializeField] double bonusPerElementPoint = 0.01;
        [Tooltip("x2 damage for a troop type at each of these counts.")]
        [SerializeField] int[] milestoneCounts = { 10, 25, 50, 100, 150, 200, 250 };

        [Header("Awakening (troop prestige)")]
        [SerializeField] int awakenAtCount = 250;
        [SerializeField] int maxStars = 5;
        [Tooltip("Each star multiplies that troop's damage by this.")]
        [SerializeField] double starDamageMultiplier = 10;
        [Tooltip("Awakening costs this many times the price the next unit would have (Nathan: awaken costs Light).")]
        [SerializeField] double awakenCostMultiplier = 5;
        [Tooltip("Each star multiplies that troop's prices by this.")]
        [SerializeField] double starCostMultiplier = 1000;

        [Header("Troop upgrades (tap a troop). Costs are multiples of that troop's NEXT unit price, so they stay relevant.")]
        [SerializeField] double strengthPerLevel = 0.25;
        [SerializeField] double strengthBaseCost = 8, strengthCostGrowth = 1.6;
        [SerializeField] int strengthMax = 50;
        [SerializeField] double furyBaseCost = 200, furyCostGrowth = 20;
        [SerializeField] int furyMax = 5;
        [SerializeField] double sunbitePerLevel = 0.005;
        [SerializeField] double sunbiteBaseCost = 30, sunbiteCostGrowth = 2.5;
        [SerializeField] int sunbiteMax = 20;

        [Header("Tapping")]
        [SerializeField] double baseTapDamage = 3;
        [Tooltip("Each tap also deals this share of one second of troop damage, so tapping stays useful late.")]
        [SerializeField, Range(0f, 1f)] float tapShareOfIncome = 0.05f;

        [Header("Offline (earns Light only; suns don't die while idle)")]
        [SerializeField, Range(0f, 1f)] float offlineRate = 0.5f;
        [Tooltip("Idle time banked before talents. The Idle branch adds up to 6 hours.")]
        [SerializeField] double baseOfflineCapHours = 2;
        [SerializeField] double maxOfflineCapHours = 8;

        [Header("Saving")]
        [SerializeField] float autosaveSeconds = 10f;

        public SaveData Data { get; private set; }
        public TroopData[] Troops => troops;

        /// <summary>For the "While you were away" popup. Zero if nothing happened.</summary>
        public double LastOfflineEarnings { get; private set; }
        public double LastOfflineSeconds { get; private set; }

        public event Action Changed;                       // something on screen needs refreshing
        public event Action<double> Tapped;                // value of the tap, for number pop-ups
        public event Action<int, bool> SunDevoured;        // (sun number, was it a Great Sun)
        public event Action<int> TroopUnlocked;            // troop index, raised by a Great Sun
        public event Action ChapterComplete;

        float autosaveTimer;

        // ---------- Lifecycle ----------

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            Data = SaveSystem.Load();
            if (Data == null || Data.version < 2) Data = SaveData.NewGame(troops.Length); // old 5-sun saves can't carry over
            if (Data.troopCounts.Length != troops.Length) Array.Resize(ref Data.troopCounts, troops.Length);
            if (Data.troopStars == null || Data.troopStars.Length != troops.Length) Array.Resize(ref Data.troopStars, troops.Length);
            if (Data.troopStrength == null || Data.troopStrength.Length != troops.Length) Array.Resize(ref Data.troopStrength, troops.Length);
            if (Data.troopFury == null || Data.troopFury.Length != troops.Length) Array.Resize(ref Data.troopFury, troops.Length);
            if (Data.troopSunbite == null || Data.troopSunbite.Length != troops.Length) Array.Resize(ref Data.troopSunbite, troops.Length);
            if (Data.troopRevealed == null || Data.troopRevealed.Length != troops.Length) Array.Resize(ref Data.troopRevealed, troops.Length);
            ApplyOfflineEarnings();
        }

        void Update()
        {
            DealDamage(IncomePerSecond() * Time.deltaTime);

            autosaveTimer += Time.deltaTime;
            if (autosaveTimer >= autosaveSeconds) { autosaveTimer = 0; SaveSystem.Save(Data); }
        }

        void OnApplicationPause(bool paused) { if (paused) SaveSystem.Save(Data); }
        void OnApplicationQuit() { SaveSystem.Save(Data); }

        // ---------- The sun ----------

        public double SunHealth(int sun)
        {
            double L = sun;
            double h = Math.Exp(healthA * L * L * L + healthB * L * L + healthC * L + healthD
                                - healthEarlyDip * Math.Exp(-(L - 1) / healthEarlyLength));
            if (sun > chapterEndSun) h *= wallMultiplier;
            return h;
        }

        public double CurrentSunHealth => SunHealth(Data.sun);
        public double SunHealthLeft => Math.Max(0, CurrentSunHealth - Data.sunDamage);
        public bool IsGreatSun(int sun) => sun % greatSunEvery == 0;
        public int ChapterEndSun => chapterEndSun;

        /// <summary>0 = fresh sun, 1 = about to die. Drives the sun's size, flares and lighting.</summary>
        public float Progress => (float)Math.Min(1.0, Data.sunDamage / CurrentSunHealth);

        /// <summary>Damage from troops, taps or flares. Also earns the same amount of Light.
        /// Kills as many suns as the damage covers.</summary>
        public void DealDamage(double amount)
        {
            if (amount <= 0) return;
            Data.light += amount;
            Data.lightEarnedTotal += amount;

            double left = amount;
            int guard = 0;
            while (left > 0 && guard++ < 1000)
            {
                double need = CurrentSunHealth - Data.sunDamage;
                if (left < need) { Data.sunDamage += left; break; }
                left -= need;
                KillSun();
            }
            Changed?.Invoke();
        }

        void KillSun()
        {
            int sun = Data.sun;
            bool great = IsGreatSun(sun);

            double bonus = SunHealth(sun) * killBonusShare;
            Data.light += bonus;
            Data.lightEarnedTotal += bonus;
            Data.embers += embersPerKill;
            Data.embersEarnedTotal += embersPerKill;
            Data.elementPoints += elementPointsPerKill;
            Data.elementPointsTotal += elementPointsPerKill;

            Data.sun++;
            Data.sunDamage = 0;

            SunDevoured?.Invoke(sun, great);
            for (int i = 0; i < troops.Length; i++)
                if (troops[i].unlockAfterSuns == sun) TroopUnlocked?.Invoke(i);

            if (sun == chapterEndSun && !Data.chapterComplete)
            {
                Data.chapterComplete = true;
                SaveSystem.Save(Data);
                ChapterComplete?.Invoke();
            }
        }

        // ---------- Light ----------

        public double TapValue
        {
            get
            {
                double v = baseTapDamage * GlobalMultiplier + IncomePerSecond() * tapShareOfIncome;
                for (int i = 0; i < troops.Length; i++)
                    if (Data.troopSunbite[i] > 0) v += TroopIncome(i) * sunbitePerLevel * Data.troopSunbite[i];
                return v;
            }
        }

        public void Tap()
        {
            double value = TapValue;
            DealDamage(value);
            Tapped?.Invoke(value);
        }

        /// <summary>Gold flares and other gifts: same as damage.</summary>
        public void AddLight(double amount) => DealDamage(amount);

        /// <summary>Removes spendable Light without healing the sun (red Wrath Flares).</summary>
        public void LoseLight(double amount)
        {
            if (amount <= 0) return;
            Data.light = Math.Max(0, Data.light - amount);
            Changed?.Invoke();
        }

        // ---------- Troops ----------

        public int Count(int troopIndex) => Data.troopCounts[troopIndex];
        public int Stars(int troopIndex) => Data.troopStars[troopIndex];
        public bool IsUnlocked(int troopIndex) => Data.sun - 1 >= troops[troopIndex].unlockAfterSuns;
        public bool IsMaxed(int troopIndex) => Count(troopIndex) >= awakenAtCount;

        public double Cost(int troopIndex)
        {
            TroopData t = troops[troopIndex];
            return t.baseCost * Math.Pow(t.costGrowth, Count(troopIndex)) * Math.Pow(starCostMultiplier, Stars(troopIndex));
        }

        public bool CanAfford(int troopIndex) =>
            IsUnlocked(troopIndex) && !IsMaxed(troopIndex) && Data.light >= Cost(troopIndex);

        public bool Buy(int troopIndex)
        {
            if (!CanAfford(troopIndex)) return false;
            Data.light -= Cost(troopIndex);
            Data.troopCounts[troopIndex]++;
            Changed?.Invoke();
            return true;
        }

        public double AwakenCost(int troopIndex)
        {
            TroopData t = troops[troopIndex];
            return t.baseCost * Math.Pow(t.costGrowth, awakenAtCount) * Math.Pow(starCostMultiplier, Stars(troopIndex)) * awakenCostMultiplier;
        }

        public bool AwakenMaxed(int troopIndex) => Stars(troopIndex) >= maxStars;

        public bool CanAwaken(int troopIndex) => IsMaxed(troopIndex) && !AwakenMaxed(troopIndex) && Data.light >= AwakenCost(troopIndex);

        /// <summary>Count goes back to 0, the troop gains a star: x10 damage, x1000 prices.</summary>
        public bool Awaken(int troopIndex)
        {
            if (!CanAwaken(troopIndex)) return false;
            Data.light -= AwakenCost(troopIndex);
            Data.troopCounts[troopIndex] = 0;
            Data.troopStars[troopIndex]++;
            SaveSystem.Save(Data);
            Changed?.Invoke();
            return true;
        }

        // ---------- Troop upgrades ----------

        public enum Upgrade { Strength, Fury, Sunbite }

        int[] Levels(Upgrade u) => u == Upgrade.Strength ? Data.troopStrength : u == Upgrade.Fury ? Data.troopFury : Data.troopSunbite;
        public int UpgradeLevel(int troopIndex, Upgrade u) => Levels(u)[troopIndex];
        public int UpgradeMax(Upgrade u) => u == Upgrade.Strength ? strengthMax : u == Upgrade.Fury ? furyMax : sunbiteMax;
        public double UpgradeEffect(Upgrade u) => u == Upgrade.Strength ? strengthPerLevel : u == Upgrade.Fury ? 2 : sunbitePerLevel;

        public double UpgradeCost(int troopIndex, Upgrade u)
        {
            double b = Cost(troopIndex); // the next unit's price (balance sim, 9 Dec)
            int l = UpgradeLevel(troopIndex, u);
            switch (u)
            {
                case Upgrade.Strength: return b * strengthBaseCost * Math.Pow(strengthCostGrowth, l);
                case Upgrade.Fury: return b * furyBaseCost * Math.Pow(furyCostGrowth, l);
                default: return b * sunbiteBaseCost * Math.Pow(sunbiteCostGrowth, l);
            }
        }

        public bool UpgradeMaxed(int troopIndex, Upgrade u) => UpgradeLevel(troopIndex, u) >= UpgradeMax(u);

        /// <summary>Upgrades need at least one of the troop.</summary>
        public bool CanBuyUpgrade(int troopIndex, Upgrade u) =>
            Count(troopIndex) > 0 && !UpgradeMaxed(troopIndex, u) && Data.light >= UpgradeCost(troopIndex, u);

        public bool BuyUpgrade(int troopIndex, Upgrade u)
        {
            if (!CanBuyUpgrade(troopIndex, u)) return false;
            Data.light -= UpgradeCost(troopIndex, u);
            Levels(u)[troopIndex]++;
            Changed?.Invoke();
            return true;
        }

        // Upgrade rows in a troop's panel: 0 Recruit, 1 Strength, 2 Fury, 3 Sunbite, 4 Awaken.
        // A row shows once the row above has been bought at least once AND you have half its price (Nathan). Shown rows stay.
        public const int UpgradeRowCount = 5;
        [SerializeField, Range(0f, 1f)] float revealAtShareOfPrice = 0.5f;

        public double RowCost(int troopIndex, int row) =>
            row == 0 ? Cost(troopIndex) : row == 4 ? AwakenCost(troopIndex) : UpgradeCost(troopIndex, (Upgrade)(row - 1));

        bool RowBought(int troopIndex, int row) =>
            row == 0 ? Count(troopIndex) > 0 || Stars(troopIndex) > 0 : row == 4 ? Stars(troopIndex) > 0 : UpgradeLevel(troopIndex, (Upgrade)(row - 1)) > 0;

        public int RowsRevealed(int troopIndex)
        {
            int n = Math.Max(1, Data.troopRevealed[troopIndex]);
            while (n < UpgradeRowCount && RowBought(troopIndex, n - 1) && Data.light >= revealAtShareOfPrice * RowCost(troopIndex, n)) n++;
            Data.troopRevealed[troopIndex] = n;
            return n;
        }

        /// <summary>Embers x elements x Forge Elves. Applies to every troop.</summary>
        public double GlobalMultiplier
        {
            get
            {
                double support = 0;
                for (int i = 0; i < troops.Length; i++)
                    if (troops[i].role == TroopRole.Support)
                        support += troops[i].supportBonusPerUnit * Count(i);
                return Math.Pow(emberMultiplier, Data.embersEarnedTotal)
                       * (1 + Data.elementPointsTotal * bonusPerElementPoint)
                       * (1 + support);
            }
        }

        double MilestoneMultiplier(int count)
        {
            double m = 1;
            foreach (int threshold in milestoneCounts) if (count >= threshold) m *= 2;
            return m;
        }

        /// <summary>Damage (and Light) per second from one troop type (0 for support troops).</summary>
        public double TroopIncome(int troopIndex)
        {
            TroopData t = troops[troopIndex];
            if (t.role == TroopRole.Support) return 0;
            int n = Count(troopIndex);
            return t.baseProduction * n * MilestoneMultiplier(n) * Math.Pow(starDamageMultiplier, Stars(troopIndex)) * GlobalMultiplier
                   * (1 + strengthPerLevel * Data.troopStrength[troopIndex]) * Math.Pow(2, Data.troopFury[troopIndex]);
        }

        public double IncomePerSecond()
        {
            double total = 0;
            for (int i = 0; i < troops.Length; i++) total += TroopIncome(i);
            return total;
        }

        // ---------- Offline ----------

        /// <summary>How many hours of idle time count, after talents. Shown in the Idle branch and the offline popup.</summary>
        public double OfflineCapHours()
        {
            double cap = baseOfflineCapHours + Data.idleHoursBonus;
            for (int i = 0; i < troops.Length; i++)
                if (troops[i].role == TroopRole.Economy) cap += troops[i].offlineCapHoursPerUnit * Count(i);
            return Math.Min(cap, maxOfflineCapHours);
        }

        /// <summary>Called by the talent web when an Idle talent is bought (or refunded, with negative values).</summary>
        public void AddIdleBonus(double hours, double lightShare)
        {
            Data.idleHoursBonus = Math.Max(0, Data.idleHoursBonus + hours);
            Data.idleLightBonus = Math.Max(0, Data.idleLightBonus + lightShare);
            SaveSystem.Save(Data);
            Changed?.Invoke();
        }

        void ApplyOfflineEarnings()
        {
            LastOfflineEarnings = 0;
            LastOfflineSeconds = 0;
            if (Data.lastSaveUnixSeconds <= 0) return;

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            double seconds = now - Data.lastSaveUnixSeconds;
            if (seconds <= 0) return; // the phone's clock moved backwards: pay nothing

            seconds = Math.Min(seconds, OfflineCapHours() * 3600.0); // also limits clock-forward cheating

            double perSecond = 0;
            for (int i = 0; i < troops.Length; i++)
            {
                double income = TroopIncome(i);
                if (troops[i].role == TroopRole.Economy) income *= troops[i].offlineIncomeMultiplier;
                perSecond += income;
            }

            double earned = perSecond * seconds * offlineRate * (1 + Data.idleLightBonus);
            if (earned <= 0) return;

            // Light only: the sun is not hurt while you're away, so every kill happens on screen.
            Data.light += earned;
            Data.lightEarnedTotal += earned;
            LastOfflineEarnings = earned;
            LastOfflineSeconds = seconds;
        }

        // ---------- Debug helpers (right-click the component's title in the Inspector) ----------

        [ContextMenu("Debug: deal 1M damage")]
        void DebugDamage() => DealDamage(1_000_000);

        [ContextMenu("Debug: kill current sun")]
        void DebugKill() => DealDamage(SunHealthLeft + 1);

        [ContextMenu("Debug: +1 h idle time")]
        void DebugIdleHour() => AddIdleBonus(1, 0);

        [ContextMenu("Debug: delete save and restart")]
        void DebugResetSave() => ResetGame();

        /// <summary>Deletes the save and starts a fresh game (sun 1, no troops).</summary>
        public void ResetGame()
        {
            SaveSystem.DeleteSave();
            Data = SaveData.NewGame(troops.Length);
            Changed?.Invoke();
        }
    }
}

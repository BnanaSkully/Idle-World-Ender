using System;

namespace WorldEnder
{
    /// <summary>
    /// Everything that is saved to disk. Kept as plain fields so Unity's JsonUtility can write it.
    /// Version 2: the level model. Nothing resets when a sun dies; the next sun just has more health.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 2;

        // The hunt
        public int sun = 1;                 // the sun being hunted now (1 = first). Sun 70 ends chapter 1.
        public double sunDamage;            // damage dealt to the current sun
        public double light;                // spendable Light
        public double lightEarnedTotal;     // for stats

        // The army (kept forever)
        public int[] troopCounts = new int[0];
        public int[] troopStars = new int[0];   // Awakenings: each star = x10 for that troop
        // Per-troop upgrades (tap a troop to buy them): see GameManager.Upgrade
        public int[] troopStrength = new int[0]; // +25% damage per level
        public int[] troopFury = new int[0];     // x2 damage per level
        public int[] troopSunbite = new int[0];  // taps deal +0.5% of this troop's damage per level
        public int[] troopRevealed = new int[0]; // how many of the 5 upgrade rows the player has seen (they stay once shown)

        // Rewards from kills
        public int embers;                  // spendable Embers (talent web)
        public int embersEarnedTotal;       // every Ember ever earned: drives the compounding bonus
        public int elementPoints;           // spendable on the element bars
        public int elementPointsTotal;      // every point ever earned: drives the element bonus
        public bool chapterComplete;        // sun 70 devoured

        // Idle talents (set by the talent web)
        public double idleHoursBonus;       // extra hours of idle time banked (up to +6)
        public double idleLightBonus;       // extra share of idle Light (0.2 = +20%)

        // Settings and bookkeeping
        public bool autoCatchFlares;        // unlocked late in the talent web
        public long lastSaveUnixSeconds;

        public static SaveData NewGame(int troopTypeCount)
        {
            return new SaveData { troopCounts = new int[troopTypeCount], troopStars = new int[troopTypeCount],
                troopStrength = new int[troopTypeCount], troopFury = new int[troopTypeCount], troopSunbite = new int[troopTypeCount], troopRevealed = new int[troopTypeCount] };
        }
    }
}

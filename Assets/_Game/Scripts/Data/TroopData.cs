using UnityEngine;

namespace WorldEnder
{
    public enum Element { None, Frost, Fire, Bifrost, Rot }

    public enum TroopRole
    {
        Damage,   // earns Light every second (the Pack, Fire Giants, Frost Giants)
        Support,  // boosts every other troop (Svartálfar)
        Economy   // earns Light, and earns extra while the player is offline (Nidhogg's Brood)
    }

    /// <summary>
    /// One troop type. Create with: right-click in the Project window > Create > World Ender > Troop.
    /// </summary>
    [CreateAssetMenu(menuName = "World Ender/Troop", fileName = "Troop")]
    public class TroopData : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "The Pack";
        [TextArea] public string flavourText = "Born in the Ironwood, raised on ash.";
        public Sprite icon;
        public Element element = Element.Bifrost;
        public TroopRole role = TroopRole.Damage;

        [Header("Unlock")]
        [Tooltip("Shows in the shop once this many suns are devoured. Wolves 0, Trolls 3, then every Great Sun: 7, 14, 21 ... 56.")]
        public int unlockAfterSuns = 0;

        [Header("Economy")]
        [Tooltip("Price of the first one, in Light.")]
        public double baseCost = 15;
        [Tooltip("Each purchase multiplies the price by this. 1.12 = +12% per troop.")]
        public float costGrowth = 1.12f;
        [Tooltip("Light per second from ONE of these (damage and economy troops).")]
        public double baseProduction = 1;

        [Header("Support troops only")]
        [Tooltip("Each support troop adds this to the global multiplier. 0.03 = +3% to all other troops.")]
        public double supportBonusPerUnit = 0.03;

        [Header("Economy troops only")]
        [Tooltip("While offline, this troop's income counts this many times over.")]
        public double offlineIncomeMultiplier = 2;
        [Tooltip("Each one raises the idle cap by this many hours. Leave at 0: idle time comes from the talent web, and the balance assumes it.")]
        public double offlineCapHoursPerUnit = 0;
    }
}

using System;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Shows the army on screen: for each troop type, a few pre-placed models switch on as you buy more.
    /// 1 bought = 1 model, then one more model each time the count doubles (2, 4, 8, 16 ...), up to the models you placed.
    /// </summary>
    public class ArmyView : MonoBehaviour
    {
        [Serializable]
        public class Squad
        {
            public int troopIndex;
            public GameObject[] members = new GameObject[0];
        }

        [SerializeField] Squad[] squads = new Squad[0];

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            // The next troop you can buy (lowest unlocked one you own none of) shows as a ghost to tap.
            int next = -1;
            foreach (var s in squads)
            {
                if (s.troopIndex < 0 || s.troopIndex >= gm.Troops.Length) continue;
                if (s.members.Length == 0 || s.members[0] == null || s.members[0].GetComponent<TroopGhost>() == null) continue;
                if (gm.Count(s.troopIndex) == 0 && gm.IsUnlocked(s.troopIndex) && (next < 0 || s.troopIndex < next)) next = s.troopIndex;
            }
            foreach (var s in squads)
            {
                if (s.troopIndex < 0 || s.troopIndex >= gm.Troops.Length) continue;
                int n = gm.Count(s.troopIndex);
                bool isGhost = n <= 0 && s.troopIndex == next;
                int show = isGhost ? 1 : n <= 0 ? 0 : 1 + Mathf.FloorToInt(Mathf.Log(n, 2f));
                for (int i = 0; i < s.members.Length; i++)
                {
                    if (s.members[i] == null) continue;
                    if (s.members[i].activeSelf != (i < show)) s.members[i].SetActive(i < show);
                    var g = s.members[i].GetComponent<TroopGhost>();
                    if (g != null) g.SetGhost(isGhost && i == 0);
                }
            }
        }
    }
}

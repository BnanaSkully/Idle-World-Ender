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
            foreach (var s in squads)
            {
                if (s.troopIndex < 0 || s.troopIndex >= gm.Troops.Length) continue;
                int n = gm.Count(s.troopIndex);
                int show = n <= 0 ? 0 : 1 + Mathf.FloorToInt(Mathf.Log(n, 2f));
                for (int i = 0; i < s.members.Length; i++)
                    if (s.members[i] != null && s.members[i].activeSelf != (i < show))
                        s.members[i].SetActive(i < show);
            }
        }
    }
}

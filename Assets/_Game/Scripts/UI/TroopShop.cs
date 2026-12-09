using System.Collections.Generic;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Fills the shop panel with one TroopRow per troop in the GameManager's list.
    /// Locked troops stay hidden until they unlock.
    /// </summary>
    public class TroopShop : MonoBehaviour
    {
        [SerializeField] TroopRow rowPrefab;
        readonly List<TroopRow> rows = new List<TroopRow>();

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null || rowPrefab == null) return;

            for (int i = 0; i < gm.Troops.Length; i++)
            {
                TroopRow row = Instantiate(rowPrefab, transform);
                row.Setup(i);
                row.gameObject.SetActive(gm.IsUnlocked(i));
                rows.Add(row);
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            for (int i = 0; i < rows.Count; i++)
            {
                bool show = gm.IsUnlocked(i);
                if (rows[i].gameObject.activeSelf != show) rows[i].gameObject.SetActive(show);
            }
        }
    }
}

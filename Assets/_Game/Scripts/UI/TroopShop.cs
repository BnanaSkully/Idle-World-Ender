using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Fills the shop panel with one TroopRow per troop in the GameManager's list.
    /// Put on the shop's content object (ideally one with a Vertical Layout Group inside a Scroll View).
    /// </summary>
    public class TroopShop : MonoBehaviour
    {
        [SerializeField] TroopRow rowPrefab;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null || rowPrefab == null) return;

            for (int i = 0; i < gm.Troops.Length; i++)
            {
                TroopRow row = Instantiate(rowPrefab, transform);
                row.Setup(i);
            }
        }
    }
}

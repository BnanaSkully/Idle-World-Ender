using UnityEngine;

namespace WorldEnder
{
    /// <summary>Marks a troop on screen so tapping it opens its upgrade panel. Needs a collider.</summary>
    public class TroopUnit : MonoBehaviour
    {
        public int troopIndex;
        [Tooltip("Where the camera looks when this troop is opened.")]
        public Vector3 focusPoint;
    }
}

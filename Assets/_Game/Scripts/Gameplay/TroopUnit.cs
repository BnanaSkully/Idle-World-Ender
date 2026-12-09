using System.Collections.Generic;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>Marks a troop on screen so tapping it opens its upgrade panel. Needs a collider.</summary>
    public class TroopUnit : MonoBehaviour
    {
        /// <summary>Every troop currently showing (the camera frames these).</summary>
        public static readonly List<TroopUnit> Visible = new List<TroopUnit>();

        public int troopIndex;
        [Tooltip("Where the camera looks when this troop is opened.")]
        public Vector3 focusPoint;

        void OnEnable() { if (!Visible.Contains(this)) Visible.Add(this); }
        void OnDisable() { Visible.Remove(this); }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace WorldEnder
{
    /// <summary>
    /// Keyboard shortcuts for testing in the Editor (and in development builds):
    ///   K = kill the current sun     M = +1M damage     F = toggle x10 speed     R = delete save and restart
    /// </summary>
    public class DevCheats : MonoBehaviour
    {
        void Update()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            var kb = Keyboard.current; var gm = GameManager.Instance;
            if (kb == null || gm == null) return;
            if (kb.kKey.wasPressedThisFrame) gm.DealDamage(gm.SunHealthLeft + 1);
            if (kb.mKey.wasPressedThisFrame) gm.DealDamage(1_000_000);
            if (kb.fKey.wasPressedThisFrame) Time.timeScale = Time.timeScale > 1f ? 1f : 10f;
            if (kb.rKey.wasPressedThisFrame) gm.ResetGame();
        }
    }
}

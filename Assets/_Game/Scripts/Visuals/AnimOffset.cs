using UnityEngine;

namespace WorldEnder
{
    /// <summary>Starts this object's Animator at a random point in its clip and speed, so copies don't move in lockstep.</summary>
    [RequireComponent(typeof(Animator))]
    public class AnimOffset : MonoBehaviour
    {
        [SerializeField] float speedJitter = 0.12f;

        void OnEnable()
        {
            var a = GetComponent<Animator>();
            if (a == null || a.runtimeAnimatorController == null) return;
            a.speed = 1f + Random.Range(-speedJitter, speedJitter);
            a.Play(0, 0, Random.value);
        }
    }
}

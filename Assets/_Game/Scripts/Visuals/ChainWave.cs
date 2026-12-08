using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Animates a rig in code, for models Meshy's animation library can't drive (Nidhogg's Brood).
    /// Each chain (tail, neck) swings like a wave travelling down its bones; the jaw snaps open and shut;
    /// the whole body bobs. Put on the model's root. Bone names are filled in for brood_rigged.fbx.
    /// Everything adds on top of the bones' rest pose, so it also layers over a normal animation if one is added later.
    /// </summary>
    public class ChainWave : MonoBehaviour
    {
        [System.Serializable]
        public class Chain
        {
            public string label = "Tail";
            [Tooltip("Bone names from the root of the chain to its tip.")]
            public string[] bones = new string[0];
            [Tooltip("Local axis each bone turns around. (1,0,0) bends the Brood's tail and neck up and down, which the side camera sees. If Unity's import turns the bones, try (0,0,1).")]
            public Vector3 axis = new Vector3(0f, 1f, 0f);
            [Tooltip("Degrees at the root; grows towards the tip.")]
            public float degrees = 8f;
            [Tooltip("How much more the tip swings than the root.")]
            public float tipMultiplier = 2f;
            public float speed = 2f;
            [Tooltip("Delay between neighbouring bones, so the swing travels down the chain.")]
            public float lag = 0.5f;
            [HideInInspector] public Transform[] transforms;
            [HideInInspector] public Quaternion[] rest;
        }

        [SerializeField] Chain[] chains =
        {
            new Chain { label = "Tail", bones = new[] { "joint_22", "joint_21", "joint_20", "joint_19", "joint_18", "joint_17", "joint_16" },
                        axis = new Vector3(1f, 0f, 0f), degrees = 7f, tipMultiplier = 2.5f, speed = 2.2f, lag = 0.55f },
            new Chain { label = "Neck (gnawing dip)", bones = new[] { "joint_34", "joint_33", "joint_32", "joint_31" },
                        axis = new Vector3(1f, 0f, 0f), degrees = 6f, tipMultiplier = 1.5f, speed = 3f, lag = 0.3f },
        };

        [Header("Jaw")]
        [SerializeField] string jawBone = "joint_61";
        [SerializeField] Vector3 jawAxis = new Vector3(1f, 0f, 0f);
        [SerializeField] float jawDegrees = 18f;
        [SerializeField] float gnawSpeed = 9f;

        [Header("Body bob")]
        [SerializeField] string bodyBone = "joint_01";
        [SerializeField] float bobHeight = 0.004f;
        [SerializeField] float bobSpeed = 4.4f;

        Transform jaw, body;
        Quaternion jawRest;
        Vector3 bodyRest;
        float seed;

        void Start()
        {
            all = GetComponentsInChildren<Transform>(true);

            foreach (var c in chains)
            {
                c.transforms = new Transform[c.bones.Length];
                c.rest = new Quaternion[c.bones.Length];
                for (int i = 0; i < c.bones.Length; i++)
                {
                    c.transforms[i] = Find(c.bones[i]);
                    if (c.transforms[i] != null) c.rest[i] = c.transforms[i].localRotation;
                    else Debug.LogWarning(name + ": no bone '" + c.bones[i] + "' for " + c.label);
                }
            }
            jaw = Find(jawBone); if (jaw != null) jawRest = jaw.localRotation;
            body = Find(bodyBone); if (body != null) bodyRest = body.localPosition;
            seed = Random.Range(0f, 10f); // a swarm of Brood shouldn't move in sync
        }

        Transform[] all;

        Transform Find(string boneName)
        {
            foreach (var t in all) if (t.name == boneName) return t;
            return null;
        }

        void LateUpdate()
        {
            float t = Time.time + seed;
            foreach (var c in chains)
            {
                if (c.transforms == null) continue;
                int n = c.transforms.Length;
                for (int i = 0; i < n; i++)
                {
                    if (c.transforms[i] == null) continue;
                    float along = n > 1 ? (float)i / (n - 1) : 0f;
                    float amp = c.degrees * Mathf.Lerp(1f, c.tipMultiplier, along);
                    float angle = Mathf.Sin(t * c.speed - i * c.lag) * amp;
                    c.transforms[i].localRotation = c.rest[i] * Quaternion.AngleAxis(angle, c.axis);
                }
            }

            if (jaw != null)
            {
                // Quick bites in bursts: gnaw, gnaw, gnaw, pause.
                float burst = Mathf.Clamp01(Mathf.Sin(t * 1.3f) * 2f);
                float open = (Mathf.Sin(t * gnawSpeed) * 0.5f + 0.5f) * burst;
                jaw.localRotation = jawRest * Quaternion.AngleAxis(open * jawDegrees, jawAxis);
            }

            if (body != null)
                body.localPosition = bodyRest + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);
        }
    }
}

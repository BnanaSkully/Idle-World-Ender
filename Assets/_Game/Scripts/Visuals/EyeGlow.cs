using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Sticks glowing eyes onto a rigged model's head bone so they follow every animation.
    /// The eye prefab: a small quad or sprite with the "World Ender/Glow Additive" material and a soft dot texture.
    /// Seen side-on, one eye is usually enough; add a second offset for creatures facing the camera.
    /// </summary>
    public class EyeGlow : MonoBehaviour
    {
        [Tooltip("Name of the head bone. Open the model in the Hierarchy to check: often 'Head' or 'head'.")]
        [SerializeField] string headBoneName = "Head";
        [SerializeField] GameObject eyePrefab;
        [Tooltip("Where each eye sits, relative to the head bone. Move it in Play mode, then copy the numbers back.")]
        [SerializeField] Vector3[] eyeOffsets = { new Vector3(0f, 0.05f, 0.12f) };
        [SerializeField] float eyeSize = 0.06f;

        [Header("Life")]
        [SerializeField, ColorUsage(false, true)] Color eyeColour = new Color(3f, 1.6f, 0.4f);
        [SerializeField] float flickerSpeed = 3f;
        [SerializeField, Range(0f, 1f)] float flickerAmount = 0.15f;
        [Tooltip("Seconds between blinks; 0 = never blink.")]
        [SerializeField] float blinkEvery = 5f;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        Transform[] eyes = new Transform[0];
        Renderer[] eyeRenderers = new Renderer[0];
        MaterialPropertyBlock block;
        Camera cam;
        float seed, blinkTimer;

        void Start()
        {
            Transform head = FindDeep(transform, headBoneName);
            if (head == null) { Debug.LogWarning(name + ": no bone called '" + headBoneName + "', so no eyes."); return; }
            if (eyePrefab == null) return;

            eyes = new Transform[eyeOffsets.Length];
            eyeRenderers = new Renderer[eyeOffsets.Length];
            for (int i = 0; i < eyeOffsets.Length; i++)
            {
                GameObject eye = Instantiate(eyePrefab, head);
                eyes[i] = eye.transform;
                eyes[i].localPosition = eyeOffsets[i];
                eyes[i].localScale = Vector3.one * eyeSize;
                eyeRenderers[i] = eye.GetComponent<Renderer>();
            }
            block = new MaterialPropertyBlock();
            cam = Camera.main;
            seed = Random.Range(0f, 100f); // so a whole army doesn't flicker in sync
            blinkTimer = Random.Range(0f, blinkEvery);
        }

        void LateUpdate()
        {
            if (eyes.Length == 0) return;
            if (cam == null) cam = Camera.main;

            float flicker = 1f + Mathf.Sin((Time.time + seed) * flickerSpeed) * flickerAmount;
            float blink = 1f;
            if (blinkEvery > 0f)
            {
                blinkTimer -= Time.deltaTime;
                if (blinkTimer < 0f) blinkTimer = blinkEvery * Random.Range(0.7f, 1.3f);
                if (blinkTimer < 0.12f) blink = 0f; // eyes shut for about a tenth of a second
            }

            for (int i = 0; i < eyes.Length; i++)
            {
                if (cam != null) eyes[i].rotation = cam.transform.rotation; // always face the camera
                if (eyeRenderers[i] == null) continue;
                eyeRenderers[i].GetPropertyBlock(block);
                block.SetColor(ColorId, eyeColour * flicker * blink);
                eyeRenderers[i].SetPropertyBlock(block);
            }
        }

        static Transform FindDeep(Transform parent, string boneName)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
                if (string.Equals(child.name, boneName, System.StringComparison.OrdinalIgnoreCase)) return child;
            return null;
        }
    }
}

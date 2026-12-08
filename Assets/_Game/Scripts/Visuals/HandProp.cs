using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Puts a prop (the Svartálf's hammer) into a rigged model's hand so it moves with the animation.
    /// Default mode aims the prop from the forearm every frame, the way a smith keeps a steady angle
    /// between arm and hammer: cocked up at the top of the lift, level and face-down at the strike.
    /// (Gluing it to the wrist made it flop around, because the wrist twists during the swing.)
    /// Put on the model's root, drag in the prop. Defaults are set for svartalf_forge.fbx + svartalf_hammer_prop.fbx.
    /// </summary>
    public class HandProp : MonoBehaviour
    {
        public enum Mode { AimWithForearm, FollowWrist }

        [SerializeField] GameObject propPrefab;
        [SerializeField] Mode mode = Mode.AimWithForearm;

        [Header("Bones (Meshy's Unity humanoid names)")]
        [SerializeField] string elbowBone = "RightLowerArm";
        [SerializeField] string handBone = "RightHand";
        [SerializeField] string fingersBone = "RightHand_End";

        [Header("Grip")]
        [Tooltip("Where the hand holds the prop, from the bottom of the handle (0) to the top (1).")]
        [SerializeField, Range(0f, 1f)] float gripHeight = 0.18f;
        [Tooltip("Where the grip sits between the wrist (0) and the fingertips (1).")]
        [SerializeField, Range(0f, 1f)] float gripAlongHand = 0.55f;
        [SerializeField] float scale = 0.4f;

        [Header("Aim with forearm")]
        [Tooltip("Angle between the forearm and the handle, in the side-view plane. -40 previewed right. " +
                 "If the hammer points back at his face at the strike, change the sign to +40.")]
        [SerializeField] float angleFromForearm = -40f;

        [Header("Follow wrist (only for Mode = FollowWrist)")]
        [SerializeField] Vector3 wristRotation = new Vector3(-90f, 0f, 0f);

        [Header("Look")]
        [Tooltip("Give the prop the body's silhouette material, so it gets the same black body and glowing rim.")]
        [SerializeField] bool matchSilhouette = true;

        Transform elbow, hand, fingers, pivot;

        void Start()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == elbowBone) elbow = t;
                else if (t.name == handBone) hand = t;
                else if (t.name == fingersBone) fingers = t;
            }
            if (hand == null) { Debug.LogWarning(name + ": no bone called '" + handBone + "'."); return; }
            if (propPrefab == null) return;

            pivot = new GameObject("PropGrip").transform;
            // Aim mode drives the pivot in world space each frame; wrist mode simply rides on the hand bone.
            pivot.SetParent(mode == Mode.FollowWrist ? hand : transform, false);
            GameObject prop = Instantiate(propPrefab, pivot);
            prop.transform.localPosition = -GripPoint(prop);
            pivot.localScale = Vector3.one * scale;

            if (matchSilhouette)
            {
                Renderer body = GetComponentInChildren<SkinnedMeshRenderer>();
                if (body != null)
                    foreach (Renderer r in prop.GetComponentsInChildren<Renderer>())
                        r.sharedMaterial = body.sharedMaterial;
                SilhouetteStyle style = GetComponent<SilhouetteStyle>();
                if (style != null) style.Apply();
            }
        }

        // The point on the handle the hand closes around, in the prop's own space.
        Vector3 GripPoint(GameObject prop)
        {
            MeshFilter mf = prop.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return Vector3.zero;
            Bounds b = mf.sharedMesh.bounds;
            return new Vector3(b.center.x, b.min.y + gripHeight * b.size.y, b.center.z);
        }

        // LateUpdate runs after the Animator has posed the bones this frame.
        void LateUpdate()
        {
            if (pivot == null) return;
            pivot.localScale = Vector3.one * scale;

            if (mode == Mode.FollowWrist)
            {
                pivot.localPosition = fingers != null ? Vector3.Lerp(Vector3.zero, fingers.localPosition, gripAlongHand) : Vector3.zero;
                pivot.localRotation = Quaternion.Euler(wristRotation);
                return;
            }

            if (elbow == null) return;
            Vector3 handPos = hand.position;
            Vector3 gripPos = fingers != null ? Vector3.Lerp(handPos, fingers.position, gripAlongHand) : handPos;

            // Forearm direction, flattened into the side-view plane so the hammer swings in the plane the camera sees.
            Vector3 side = transform.right;
            Vector3 forearm = Vector3.ProjectOnPlane(handPos - elbow.position, side);
            if (forearm.sqrMagnitude < 1e-8f) return;
            forearm.Normalize();

            Vector3 handle = Quaternion.AngleAxis(angleFromForearm, side) * forearm;
            pivot.position = gripPos;
            pivot.rotation = Quaternion.LookRotation(side, handle); // prop's up = handle, head swings in the side plane
        }
    }
}

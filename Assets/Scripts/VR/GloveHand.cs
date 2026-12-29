using System.Collections.Generic;
using UnityEngine;

namespace SnowVR
{
    /// <summary>Your hand in a ski glove (hand shape from the Meta SDK). Fingers close when you squeeze.</summary>
    public class GloveHand : MonoBehaviour
    {
        struct Joint { public Transform bone; public Quaternion rest; public Vector3 axis; public float max; public bool index, thumb; }
        readonly List<Joint> joints = new();
        float grip, trigger;
        /// <summary>The middle of the closed fist, seen from the controller.</summary>
        public Vector3 Fist { get; private set; }

        public static GloveHand Make(Transform anchor, bool left)
        {
            var prefab = left ? Art.I.handLeft : Art.I.handRight; if (prefab == null) return null;
            var g = Instantiate(prefab, anchor).AddComponent<GloveHand>(); g.name = "Glove"; g.Setup(anchor, left ? "b_l_" : "b_r_", left ? "l_" : "r_"); return g;
        }

        Transform Find(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

        void Setup(Transform anchor, string b, string m)
        {
            foreach (var a in GetComponentsInChildren<Animator>()) a.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>()) { r.sharedMaterial = Art.I.glove; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; }
            Transform wrist = Find(b + "wrist"), middle = Find(b + "middle1"), index = Find(b + "index1"), pinky = Find(b + "pinky1"), tip = Find(b + "middle_null");
            transform.localScale *= 0.205f / Vector3.Distance(wrist.position, tip.position); // a thick glove is a bit bigger than a hand
            var ahead = (middle.position - wrist.position).normalized; var up = Vector3.ProjectOnPlane(index.position - pinky.position, ahead).normalized;
            transform.rotation = anchor.rotation * Quaternion.Inverse(Quaternion.LookRotation(ahead, up)) * transform.rotation; transform.position += anchor.TransformPoint(new Vector3(0, -0.015f, -0.09f)) - wrist.position;
            var knuckles = (index.position - pinky.position).normalized;
            foreach (var f in new[] { "index", "middle", "ring", "pinky" })
            {
                Transform pad = Find(m + f + "_finger_pad_marker"), nail = Find(m + f + "_fingernail_marker"); var dir = Find(b + f + "_null").position - Find(b + f + "1").position;
                float sign = pad != null && nail != null ? Mathf.Sign(Vector3.Dot(Vector3.Cross(knuckles, dir), pad.position - nail.position)) : 1;
                for (int i = 1; i <= 3; i++) Add(Find(b + f + i), knuckles * sign, i == 1 ? 62 : i == 2 ? 88 : 55, f == "index", false);
            }
            Transform t1 = Find(b + "thumb1"), t3 = Find(b + "thumb3"); var towards = Vector3.Cross(t3.position - t1.position, middle.position - t3.position).normalized;
            Add(t1, towards, 12, false, true); Add(Find(b + "thumb2"), towards, 26, false, true); Add(t3, towards, 34, false, true);
            Set(0.8f, 0.8f); var sum = Vector3.zero;
            foreach (var f in new[] { "index", "middle", "ring" }) sum += Find(b + f + "1").position + Find(b + f + "2").position + Find(b + f + "3").position + Find(b + f + "_null").position;
            Fist = anchor.InverseTransformPoint(sum / 12); Set(0, 0);
            // The knitted cuff of the jacket.
            var cuff = new MeshKit { paint = MeshKit.C(0.05f, 0.055f, 0.07f, 0.12f) }; cuff.Loft(new[] { (new Vector3(0, -0.015f, -0.085f), Vector3.right * 0.040f, Vector3.up * 0.040f), (new Vector3(0, -0.015f, -0.115f), Vector3.right * 0.046f, Vector3.up * 0.045f), (new Vector3(0, -0.017f, -0.15f), Vector3.right * 0.047f, Vector3.up * 0.046f) }, 14, false);
            cuff.paint = MeshKit.C(1, 1, 1, 0.32f); const int n = 31; var rings = new (Vector3, Vector3, Vector3)[n]; for (int i = 0; i < n; i++) { // A smooth shell sleeve: snug at the wrist, wider at the elbow, with a few uneven soft folds.
                float a = i / (n - 1f), fold = 0.0022f * Mathf.Sin(a * 19 + 1.3f * Mathf.Sin(a * 7)) * Mathf.Clamp01(a * 5), r = Mathf.Lerp(0.050f, 0.071f, Mathf.Pow(a, 0.8f)) + fold; rings[i] = (new Vector3(0.003f * Mathf.Sin(a * 11), -0.017f - 0.05f * a * a, -0.128f - 0.26f * a), Quaternion.Euler(0, 0, 0) * Vector3.right * r, Vector3.up * (r * (0.95f + 0.03f * Mathf.Sin(a * 9)))); } cuff.Loft(rings, 22); cuff.paint = MeshKit.C(0.035f, 0.036f, 0.042f, 0.25f); cuff.Loft(new[] { (new Vector3(0, -0.017f, -0.133f), Vector3.right * 0.0535f, Vector3.up * 0.0515f), (new Vector3(0, -0.018f, -0.160f), Vector3.right * 0.0555f, Vector3.up * 0.0535f) }, 22, false); cuff.Box(new Vector3(0.008f, 0.0375f, -0.147f), new Vector3(0.036f, 0.004f, 0.021f));
            sleeve = Art.Show("Sleeve", cuff.Build("Sleeve"), Art.I.wear, anchor).GetComponent<Renderer>();
        }
        Renderer sleeve;
        public void Dress(Outfit o) { Art.Paint(sleeve, o, Slot.Jacket, 3); var c = Shop.Colours[o.Colour(Slot.Gloves)]; var b = new MaterialPropertyBlock(); b.SetColor("_Color", (o.Design(Slot.Gloves) == 0 ? c.main : Color.Lerp(c.main, c.second, 0.6f)) * 3 + new Color(0.06f, 0.06f, 0.065f)); foreach (var r in GetComponentsInChildren<Renderer>()) if (r != sleeve) r.SetPropertyBlock(b); }

        void Add(Transform bone, Vector3 axis, float max, bool index, bool thumb) { if (bone != null) joints.Add(new Joint { bone = bone, rest = bone.localRotation, axis = bone.InverseTransformDirection(axis).normalized, max = max, index = index, thumb = thumb }); }
        public void Squeeze(float g, float t, float dt) { float k = Mathf.Min(1, 18 * dt); Set(Mathf.Lerp(grip, g, k), Mathf.Lerp(trigger, t, k)); }
        public void Set(float g, float t) { grip = g; trigger = t; foreach (var j in joints) j.bone.localRotation = j.rest * Quaternion.AngleAxis(j.max * (j.index ? Mathf.Lerp(0.08f, 1, t) : Mathf.Lerp(0.14f, 1, g)), j.axis); }
    }
}

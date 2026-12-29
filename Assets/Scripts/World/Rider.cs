using System.IO;
using UnityEngine;

namespace SnowVR
{
    public enum Mode : byte { Lodge, Ready, Count, Ride, Done, Lift }

    /// <summary>Everything about one rider at one moment. This is also what friends send each other.</summary>
    public struct RiderPose
    {
        public Mode mode; public byte gear; public int seed; public bool backwards, air, down, goofy;
        public Vector3 pos, vel; public float yaw, edge, skid, brake, time, liftAt; public Outfit outfit;
        public Vector3 head, left, right; public Quaternion headTurn, leftTurn, rightTurn;

        public void Write(BinaryWriter w)
        {
            w.Write((byte)mode); w.Write(gear); w.Write(seed); w.Write((byte)((backwards ? 1 : 0) | (air ? 2 : 0) | (down ? 4 : 0) | (goofy ? 8 : 0)));
            V(w, pos); V(w, vel); foreach (float f in new[] { yaw, edge, skid, brake, time, liftAt }) w.Write(f);
            V(w, head); V(w, left); V(w, right); Q(w, headTurn); Q(w, leftTurn); Q(w, rightTurn); outfit.Write(w);
        }

        public static RiderPose Read(BinaryReader r)
        {
            var p = new RiderPose { mode = (Mode)r.ReadByte(), gear = (byte)Mathf.Min(r.ReadByte(), Gear.All.Length - 1), seed = r.ReadInt32() }; byte b = r.ReadByte(); p.backwards = (b & 1) != 0; p.air = (b & 2) != 0; p.down = (b & 4) != 0; p.goofy = (b & 8) != 0;
            p.pos = V(r); p.vel = V(r); p.yaw = F(r); p.edge = F(r); p.skid = F(r); p.brake = F(r); p.time = F(r); p.liftAt = F(r); p.head = V(r); p.left = V(r); p.right = V(r); p.headTurn = Q(r); p.leftTurn = Q(r); p.rightTurn = Q(r); p.outfit = Outfit.Read(r); return p;
        }

        static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static void Q(BinaryWriter w, Quaternion q) { w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); }
        static float F(BinaryReader r) { float f = r.ReadSingle(); return float.IsNaN(f) || float.IsInfinity(f) ? 0 : Mathf.Clamp(f, -100000, 100000); } // never trust broken numbers
        static Vector3 V(BinaryReader r) => new(F(r), F(r), F(r));
        static Quaternion Q(BinaryReader r) { var q = new Quaternion(F(r), F(r), F(r), F(r)); return q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w < 0.5f ? Quaternion.identity : q.normalized; }
    }

    /// <summary>
    /// A person on the mountain with a real body: a friend, or a computer rider. Feet stay on the board or skis,
    /// knees and hips follow, hands and head are where they really are.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class Rider : MonoBehaviour
    {
        public RiderPose now, target; public GearView Gear { get; private set; }
        public Vector3 HeadAt => head != null ? head.position : now.head;
        Animator anim; Transform hips, spine, chest, head; Transform[] bones; Quaternion[] rest; Vector3 hipsRest; Quaternion headOff, footL, footR, handL, handR; float legLen, spineLen, headUp;
        Transform poleL, poleR; SnowFx fx; TextMesh tag; Transform tagT; AudioSource edgeSound; bool started;
        /// <summary>true = this rider's numbers come over the internet and must be smoothed.</summary>
        public bool remote;

        public static Rider Make(string name, Outfit look, bool nameTag)
        {
            var prefab = Art.I.riders[look.body % Art.I.riders.Length]; var go = Instantiate(prefab); go.name = name; var r = go.AddComponent<Rider>(); r.Setup(name, nameTag); r.Dress(look); return r;
        }

        public Outfit outfit { get; private set; }
        public void Dress(Outfit o)
        {
            outfit = o; Gear.Dress(o);
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r is SkinnedMeshRenderer) Art.PaintSuit(r, o); else if (r.name == "Helmet") Art.Paint(r, o, Slot.Helmet, 1); else if (r.name == "Goggles") Art.Paint(r, o, Slot.Goggles, 2); else if (r.name == "Collar") Art.Paint(r, o, Slot.Jacket, 5);
        }

        void Setup(string who, bool nameTag)
        {
            anim = GetComponent<Animator>(); anim.enabled = false;
            Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
            hips = B(HumanBodyBones.Hips); spine = B(HumanBodyBones.Spine); chest = B(HumanBodyBones.Chest); head = B(HumanBodyBones.Head);
            bones = hips.GetComponentsInChildren<Transform>(); rest = new Quaternion[bones.Length]; for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation; hipsRest = hips.localPosition;
            var inv = Quaternion.Inverse(transform.rotation); headOff = inv * head.rotation; footL = inv * B(HumanBodyBones.LeftFoot).rotation; footR = inv * B(HumanBodyBones.RightFoot).rotation;
            // The hand's own frame: fingers ahead, thumb up.
            Quaternion Frame(bool left) { var h = B(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var f = B(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal); var th = B(left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal); var d = (f.position - h.position).normalized; return Quaternion.Inverse(Quaternion.LookRotation(d, Vector3.ProjectOnPlane(th.position - h.position, d))) * h.rotation; }
            handL = Frame(true); handR = Frame(false);
            legLen = Vector3.Distance(B(HumanBodyBones.LeftUpperLeg).position, B(HumanBodyBones.LeftLowerLeg).position) + Vector3.Distance(B(HumanBodyBones.LeftLowerLeg).position, B(HumanBodyBones.LeftFoot).position);
            spineLen = Vector3.Distance(hips.position, head.position); headUp = 0.10f;
            foreach (var r in GetComponentsInChildren<Renderer>()) { r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; if (r is SkinnedMeshRenderer k) { k.updateWhenOffscreen = true; k.quality = SkinQuality.Bone2; } }
            Gear = GearView.Make(who, 0); fx = SnowFx.Make(who);
            poleL = Art.Show("PoleL", Art.I.pole, Art.I.paint, transform.parent).transform; poleR = Art.Show("PoleR", Art.I.pole, Art.I.paint, transform.parent).transform;
            edgeSound = gameObject.AddComponent<AudioSource>(); edgeSound.clip = Art.Clip("carve"); edgeSound.loop = true; edgeSound.spatialBlend = 1; edgeSound.minDistance = 2; edgeSound.maxDistance = 45; edgeSound.volume = 0; edgeSound.dopplerLevel = 0.6f; edgeSound.Play();
            if (!nameTag) return;
            tag = Art.Text("Name", null, Vector3.zero, 0.03f, new Color(0.93f, 0.97f, 1)); tag.text = Panel.Nice(who); tagT = tag.transform;
        }

        public void Show(RiderPose p) { target = p; if (!started || !remote || p.mode != now.mode || (p.pos - now.pos).sqrMagnitude > 400) { now = p; started = true; } }

        void Update()
        {
            if (!started) return; float dt = Time.deltaTime;
            if (remote)
            {
                // Keep moving between messages, and slide softly to the newest place.
                target.pos += target.vel * dt; target.head += target.vel * dt; target.left += target.vel * dt; target.right += target.vel * dt; float k = 1 - Mathf.Exp(-14 * dt);
                var q = target; q.pos = Vector3.Lerp(now.pos, target.pos, k); var d = q.pos - target.pos; q.head = d + target.head; q.left = d + Vector3.Lerp(now.left - now.pos, target.left - target.pos, k) + target.pos; q.right = d + Vector3.Lerp(now.right - now.pos, target.right - target.pos, k) + target.pos;
                q.head = q.pos + Vector3.Lerp(now.head - now.pos, target.head - target.pos, k); q.headTurn = Quaternion.Slerp(now.headTurn, target.headTurn, k); q.leftTurn = Quaternion.Slerp(now.leftTurn, target.leftTurn, k); q.rightTurn = Quaternion.Slerp(now.rightTurn, target.rightTurn, k);
                q.yaw = Mathf.LerpAngle(now.yaw * Mathf.Rad2Deg, target.yaw * Mathf.Rad2Deg, k) * Mathf.Deg2Rad; q.edge = Mathf.Lerp(now.edge, target.edge, k); now = q;
            }
            bool riding = now.mode == Mode.Ride || now.mode == Mode.Done;
            fx.Ride(now.pos, now.vel, now.yaw, now.edge, now.skid, Gear.gear.board, riding && !now.air && !now.down, dt);
            edgeSound.volume = riding && !now.air ? Mathf.Clamp01(now.vel.magnitude / 16) * (0.15f + Mathf.Abs(now.edge) / 70) : 0;
        }

        void LateUpdate() { if (started) Pose(Time.deltaTime); }

        /// <summary>Puts the whole body in place. Also called by the picture tests.</summary>
        public void Pose(float dt)
        {
            Gear.Use(now.gear); Gear.goofy = now.goofy; bool board = Gear.gear.board, lift = now.mode == Mode.Lift;
            var travel = Quaternion.Euler(0, now.yaw * Mathf.Rad2Deg, 0);
            if (lift) { var q = Quaternion.Euler(-8, now.yaw * Mathf.Rad2Deg, 0); Gear.Set(now.pos, q, 0, 0, dt); }
            else Gear.Ride(now.pos, now.air ? Vector3.Lerp(Vector3.up, Mountain.Normal(now.pos.x, now.pos.z), 0.5f) : Mountain.Normal(now.pos.x, now.pos.z, 0.6f), now.yaw, now.edge, now.brake, now.backwards, dt);
            // Which way the chest looks: ahead on skis, sideways on a board.
            var face = travel * (board && !lift ? (now.goofy ? Vector3.left : Vector3.right) : Vector3.forward); if (now.backwards && !lift) face = -face;
            if (board && !lift) face = Vector3.Slerp(face, travel * Vector3.forward, 0.28f);
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i]; hips.localPosition = hipsRest;
            transform.rotation = Quaternion.LookRotation(face);
            Vector3 aL = Gear.Ankle(true) - Vector3.up * 0.17f, aR = Gear.Ankle(false) - Vector3.up * 0.17f, feet = (aL + aR) / 2;
            var neck = now.head - now.headTurn * new Vector3(0, headUp, 0.07f);
            Vector3 pelvis;
            if (lift) pelvis = neck - Vector3.up * spineLen * 0.97f - face * 0.06f;
            else
            {
                float height = Mathf.Clamp(neck.y - feet.y - spineLen * 0.95f, 0.38f, legLen * 0.985f); var flat = neck - feet; flat.y = 0;
                float bent = 1 - height / legLen; pelvis = feet + Vector3.up * height + Vector3.ClampMagnitude(flat, 0.5f) * 0.45f - face * (0.10f + bent * 0.35f);
                if ((neck - pelvis).magnitude > spineLen * 1.02f) pelvis = neck - (neck - pelvis).normalized * spineLen * 1.02f;
            }
            hips.position = pelvis;
            Aim(spine, head.position, neck, 0.6f); Aim(chest, head.position, neck, 1);
            head.rotation = now.headTurn * headOff;
            Transform T(HumanBodyBones b) => anim.GetBoneTransform(b);
            Leg(T(HumanBodyBones.LeftUpperLeg), T(HumanBodyBones.LeftLowerLeg), T(HumanBodyBones.LeftFoot), aL, Gear.Knee(true) + Vector3.up * 0.2f); Leg(T(HumanBodyBones.RightUpperLeg), T(HumanBodyBones.RightLowerLeg), T(HumanBodyBones.RightFoot), aR, Gear.Knee(false) + Vector3.up * 0.2f);
            T(HumanBodyBones.LeftFoot).rotation = Gear.Left.rotation * footL; T(HumanBodyBones.RightFoot).rotation = Gear.Right.rotation * footR;
            var side = Vector3.Cross(Vector3.up, face);
            Arm(T(HumanBodyBones.LeftUpperArm), T(HumanBodyBones.LeftLowerArm), T(HumanBodyBones.LeftHand), now.left, now.leftTurn, handL, -side * 0.7f + Vector3.down - face * 0.35f, true);
            Arm(T(HumanBodyBones.RightUpperArm), T(HumanBodyBones.RightLowerArm), T(HumanBodyBones.RightHand), now.right, now.rightTurn, handR, side * 0.7f + Vector3.down - face * 0.35f, false);
            poleL.gameObject.SetActive(!board); poleR.gameObject.SetActive(!board);
            if (!board) { Vector3 pl = T(HumanBodyBones.LeftHand).position + now.leftTurn * new Vector3(0.02f, 0, 0.09f), pr = T(HumanBodyBones.RightHand).position + now.rightTurn * new Vector3(-0.02f, 0, 0.09f); poleL.SetPositionAndRotation(pl, now.leftTurn * PoleTilt); poleR.SetPositionAndRotation(pr, now.rightTurn * PoleTilt); }
            var cam = World.I != null && World.I.eye != null ? World.I.eye : Camera.main;
            if (tagT != null && cam != null) { tagT.position = now.head + Vector3.up * 0.42f; tagT.rotation = Quaternion.LookRotation(tagT.position - cam.transform.position); float far = Vector3.Distance(cam.transform.position, tagT.position); tagT.localScale = Vector3.one * Mathf.Clamp(far / 14, 0.45f, 5); }
        }

        /// <summary>How a pole sits in a hand that points ahead.</summary>
        public static readonly Quaternion PoleTilt = Quaternion.Euler(38, 0, 0);

        static void Aim(Transform bone, Vector3 from, Vector3 to, float how) => bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from - bone.position, to - bone.position), how) * bone.rotation;

        static void Leg(Transform a, Transform b, Transform c, Vector3 target, Vector3 hint) => Bend(a, b, c, target, hint);
        static void Arm(Transform a, Transform b, Transform c, Vector3 target, Quaternion turn, Quaternion frame, Vector3 elbow, bool left)
        {
            Bend(a, b, c, target - turn * new Vector3(0, 0, 0.09f), elbow); c.rotation = turn * frame;
            foreach (Transform finger in c) Curl(finger, turn * (left ? Vector3.right : Vector3.left), turn * Vector3.forward);
        }
        // Closed fist around the pole.
        static void Curl(Transform f, Vector3 palm, Vector3 ahead) { if (f.name.ToLower().Contains("thumb")) return; var axis = Vector3.Cross(ahead, palm); for (int i = 0; i < 3 && f != null; i++) { f.rotation = Quaternion.AngleAxis(i == 0 ? 60 : 75, axis) * f.rotation; f = f.childCount > 0 ? f.GetChild(0) : null; } }

        /// <summary>Bends an arm or a leg so its end reaches the target, with elbow or knee towards the hint.</summary>
        public static void Bend(Transform a, Transform b, Transform c, Vector3 target, Vector3 hint)
        {
            float ab = Vector3.Distance(a.position, b.position), bc = Vector3.Distance(b.position, c.position); var to = target - a.position; if (to.sqrMagnitude < 0.0001f) return;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(ab - bc) + 0.001f, ab + bc - 0.001f); var dir = to.normalized; var bend = Vector3.ProjectOnPlane(hint, dir).normalized;
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2 * ab * d), -1, 1); var joint = a.position + dir * (cos * ab) + bend * (Mathf.Sqrt(1 - cos * cos) * ab);
            a.rotation = Quaternion.FromToRotation(b.position - a.position, joint - a.position) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + dir * d - b.position) * b.rotation;
        }

        void OnDestroy() { foreach (var o in new Component[] { Gear, fx, poleL, poleR, tagT }) if (o != null) Destroy(o.gameObject); }

        /// <summary>A believable body for a computer rider: arms out for balance, low in turns, crouched for speed.</summary>
        public static RiderPose FromSim(RideSim s, int gear, bool goofy, float t, RideInput i)
        {
            bool board = s.gear.board; var fwd = Quaternion.Euler(0, s.yaw * Mathf.Rad2Deg, 0); float low = Mathf.Clamp01(Mathf.Abs(s.edge) / 60 + i.tuck * 0.8f + (s.inAir ? 0.35f : 0)), lean = s.edge / 56;
            var p = new RiderPose { mode = s.finished ? Mode.Done : Mode.Ride, gear = (byte)gear, seed = s.plan.seed, backwards = s.backwards, air = s.inAir, down = s.down, goofy = goofy, pos = s.pos, vel = s.vel, yaw = s.yaw, edge = s.edge, skid = s.skid, brake = i.brake, time = s.time };
            float sway = Mathf.Sin(t * 1.7f) * 0.03f;
            p.head = s.pos + fwd * new Vector3(lean * 0.30f, 1.62f - low * 0.38f, 0.10f + i.tuck * 0.2f); p.headTurn = Quaternion.LookRotation(Vector3.Slerp(fwd * Vector3.forward, Quaternion.Euler(0, Mountain.Direction(s.pos.z), 0) * Vector3.forward, 0.5f)) * Quaternion.Euler(8, 0, -lean * 12);
            if (board) { float g = goofy ? -1 : 1; p.left = s.pos + fwd * new Vector3(0.16f * g + lean * 0.35f, 1.08f - low * 0.25f + sway, 0.62f * g); p.right = s.pos + fwd * new Vector3(0.22f * g + lean * 0.3f, 1.12f - low * 0.2f - sway, -0.52f * g); p.leftTurn = Quaternion.LookRotation(fwd * new Vector3(0.5f * g, -0.15f, g)); p.rightTurn = Quaternion.LookRotation(fwd * new Vector3(0.7f * g, -0.15f, -g)); }
            else { p.left = s.pos + fwd * new Vector3(-0.42f + lean * 0.3f, 0.98f - low * 0.28f - lean * 0.12f + sway, 0.46f); p.right = s.pos + fwd * new Vector3(0.42f + lean * 0.3f, 0.98f - low * 0.28f + lean * 0.12f - sway, 0.46f); p.leftTurn = fwd * Quaternion.Euler(14, 12, 0); p.rightTurn = fwd * Quaternion.Euler(14, -12, 0); }
            if (s.down) { p.head = s.pos + fwd * new Vector3(0.45f, 0.45f, -0.1f); p.left = p.head + fwd * new Vector3(0.1f, -0.25f, 0.5f); p.right = p.head + fwd * new Vector3(0.3f, -0.2f, -0.4f); }
            return p;
        }
    }
}

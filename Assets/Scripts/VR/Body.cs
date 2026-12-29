using UnityEngine;
using UnityEngine.XR;

namespace SnowVR
{
    /// <summary>Your real head and hands. On a PC without a headset the arrow keys pretend to be a body; tests can take over too.</summary>
    [DefaultExecutionOrder(-50)]
    public class Body : MonoBehaviour
    {
        public Transform head, left, right; // the camera and the two hand anchors of the rig
        public Transform space;

        /// <summary>Tests and the keyboard put a pretend body here (points as seen from the rig).</summary>
        public class Pretend { public Vector3 head = new(0, 1.65f, 0), left = new(-0.28f, 1.02f, 0.38f), right = new(0.28f, 1.02f, 0.38f); public Quaternion look = Quaternion.identity, leftTurn = Quaternion.identity, rightTurn = Quaternion.identity; public float grips, trigger, gripL, turn, brake; public bool skip; }
        public Pretend pretend;

        public float GripL { get; private set; }
        public float GripR { get; private set; }
        public float TriggerL { get; private set; }
        public float TriggerR { get; private set; }
        public bool PressL { get; private set; } // trigger pulled in this frame
        public bool PressR { get; private set; }
        public bool Menu { get; private set; }
        /// <summary>A or X: skip the chairlift.</summary>
        public bool Skip { get; private set; }
        /// <summary>Right stick pushed to a side: -1 or 1, for one picture.</summary>
        public int Turn { get; private set; }
        /// <summary>The time of this picture. On the headset it is always a whole number of pictures, so nothing trembles when the clock does.</summary>
        public static float Dt { get; private set; }
        static float Even() { float d = Time.deltaTime; if (Application.isEditor || OVRManager.display == null) return d; float hz = OVRManager.display.displayFrequency; if (hz < 30) return d; return Mathf.Clamp(Mathf.Round(d * hz), 1, 5) / hz; }
        bool turned;
        public bool BothGrips => GripL > 0.6f && GripR > 0.6f;
        float wasL, wasR, buzz;

        void Start()
        {
            if (pretend == null && !XRSettings.isDeviceActive && Application.isEditor) pretend = new Pretend();
            if (!Application.isEditor) StartCoroutine(FullSpeed());
        }

        /// <summary>Ask the headset for full power, and less detail at the edge of your view where you don't look.</summary>
        static System.Collections.IEnumerator FullSpeed()
        {
            for (int i = 0; i < 5; i++) // the headset may not be ready in the first second
            {
                yield return new WaitForSecondsRealtime(i == 0 ? 0.5f : 2);
                Screens.Clear(); SubsystemManager.GetSubsystems(Screens); foreach (var s in Screens) if (s.running) { s.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.None; s.foveatedRenderingLevel = 1; Debug.Log($"[Speed] soft edges {s.foveatedRenderingLevel}"); }
                OVRManager.suggestedCpuPerfLevel = OVRManager.ProcessorPerformanceLevel.SustainedHigh; OVRManager.suggestedGpuPerfLevel = OVRManager.ProcessorPerformanceLevel.SustainedHigh;
                float best = 72; if (OVRManager.display != null) foreach (float f in OVRManager.display.displayFrequenciesAvailable) if (f <= 72.5f) best = Mathf.Max(best, f);
                if (OVRManager.display != null) OVRManager.display.displayFrequency = best;
            }
        }

        static readonly System.Collections.Generic.List<XRDisplaySubsystem> Screens = new();

        void Update()
        {
            Pace.Tick(); Skip = pretend != null ? pretend.skip || !Application.isBatchMode && Input.GetKeyDown(KeyCode.K) : OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch) || OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch);
            Dt = Even(); if (pretend != null)
            {
                Keys(); head.SetPositionAndRotation(transform.TransformPoint(pretend.head), transform.rotation * pretend.look); left.SetPositionAndRotation(transform.TransformPoint(pretend.left), transform.rotation * pretend.leftTurn); right.SetPositionAndRotation(transform.TransformPoint(pretend.right), transform.rotation * pretend.rightTurn);
                GripL = Mathf.Max(pretend.grips, pretend.gripL); GripR = pretend.grips; TriggerL = pretend.brake; TriggerR = Mathf.Max(pretend.trigger, pretend.brake);
            }
            else
            {
                GripL = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.LTouch); GripR = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.RTouch);
                TriggerL = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.LTouch); TriggerR = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
            }
            float stick = pretend != null ? pretend.turn : OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch).x; Turn = !turned && Mathf.Abs(stick) > 0.7f ? (int)Mathf.Sign(stick) : 0; if (Turn != 0) turned = true; else if (Mathf.Abs(stick) < 0.4f) turned = false;
            Menu = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.LTouch) || OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch) || Input.GetKeyDown(KeyCode.M);
            PressL = TriggerL > 0.6f && wasL <= 0.6f; PressR = TriggerR > 0.6f && wasR <= 0.6f; wasL = TriggerL; wasR = TriggerR;
        }

        void Keys()
        {
            if (Application.isBatchMode) return; float x = Input.GetAxisRaw("Horizontal"), y = Input.GetAxisRaw("Vertical"), dt = Time.deltaTime * 5;
            pretend.head = Vector3.Lerp(pretend.head, new Vector3(x * 0.16f, y > 0 ? 1.3f : 1.65f, y < 0 ? -0.26f : 0), dt); pretend.grips = Input.GetKey(KeyCode.Space) ? 1 : 0; pretend.gripL = Input.GetKey(KeyCode.LeftShift) ? 1 : 0; pretend.turn = Input.GetKey(KeyCode.E) ? 1 : Input.GetKey(KeyCode.Q) ? -1 : 0;
        }

        /// <summary>A point as seen from the rig, not moving with the ride.</summary>
        public Vector3 Local(Transform t) => transform.InverseTransformPoint(t.position);

        public void Buzz(float l, float r, float speed = 0.5f)
        {
            if (pretend != null || Time.unscaledTime < buzz) return; buzz = Time.unscaledTime + 0.04f;
            OVRInput.SetControllerVibration(speed, Mathf.Clamp01(l), OVRInput.Controller.LTouch); OVRInput.SetControllerVibration(speed, Mathf.Clamp01(r), OVRInput.Controller.RTouch);
        }
    }
}

using UnityEngine;

namespace SnowVR
{
    /// <summary>Words on a sign: you only see them from the front, and not from the other side of the mountain.</summary>
    public class OneSided : MonoBehaviour
    {
        Renderer r; void Awake() => r = GetComponent<Renderer>();
        void LateUpdate() { var c = World.I != null && World.I.eye != null ? World.I.eye : Camera.main; if (c == null) return; var d = transform.position - c.transform.position; bool on = Vector3.Dot(d, transform.forward) > 0 && d.sqrMagnitude < 150 * 150; if (r.enabled != on) r.enabled = on; }
    }
}

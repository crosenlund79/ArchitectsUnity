using UnityEngine;

namespace Architects.World
{
    /// <summary>A door leaf in the scene, matched to the rules by id.</summary>
    public sealed class DoorView : MonoBehaviour
    {
        public int Id; public bool Overhead; float now, target;
        public void Set(bool open, bool instant) { target = open ? 1 : 0; if (instant) { now = target; Pose(); } }
        void Update() { if (Mathf.Approximately(now, target)) return; now = Mathf.MoveTowards(now, target, Time.deltaTime * 2.6f); Pose(); }
        void Pose() { float k = Mathf.SmoothStep(0, 1, now); if (Overhead) transform.localPosition = new Vector3(transform.localPosition.x, k * 2.35f, transform.localPosition.z); else transform.localRotation = Quaternion.Euler(0, k * 96, 0); }
    }
}

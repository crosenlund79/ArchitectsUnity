using UnityEngine;
using UnityEngine.InputSystem;

namespace Architects.Game
{
    /// <summary>Orbit camera: pan, rotate, zoom, and a gentle pull towards events unless the player is steering.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; } public Vector3 Focus => pos; public float Yaw => yaw; public bool Locked;
        Vector3 pos, goal; float yaw = 22, yawGoal = 22, pitch = 50, dist = 24, distGoal = 24, shake, steered; float driftSpeed;

        public void Init(Camera cam) { Cam = cam; cam.fieldOfView = 30; }
        public void Jump(Vector3 at, float y, float d, float p = 50) { pitch = p; pos = goal = at; yaw = yawGoal = y; dist = distGoal = d; driftSpeed = 0; Apply(); }
        public void Drift(float degreesPerSecond) => driftSpeed = degreesPerSecond;
        public void Look(Vector3 at, bool force = false) { if (force || Time.unscaledTime - steered > 1.2f) goal = at; }
        public void Zoom(float d) { if (Time.unscaledTime - steered > 1.2f) distGoal = d; }
        /// <summary>Both ends of something in view: from far enough back that neither is under the interface.</summary>
        public void Frame(Vector3 a, Vector3 b) { Look((a + b) / 2, true); Zoom(Mathf.Clamp(Vector3.Distance(a, b) * 2.3f, 14, 34)); }
        /// <summary>Moves only if the spot is off the screen or under the cards and the equipment bar.</summary>
        public void Reveal(Vector3 at) { var p = Cam.WorldToViewportPoint(at); if (p.z < 0 || p.x < .16f || p.x > .84f || p.y < .2f || p.y > .86f) Look(at, true); }
        public void Shake(float k) => shake = Mathf.Max(shake, k);
        public float Distance => distGoal;

        public void Steer(bool pointerOnUi)
        {
            if (Locked) return; var k = Keyboard.current; var m = Mouse.current; if (k == null || m == null) return; float dt = Time.unscaledDeltaTime; Vector2 pan = default;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) pan.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) pan.y--; if (k.aKey.isPressed || k.leftArrowKey.isPressed) pan.x--; if (k.dKey.isPressed || k.rightArrowKey.isPressed) pan.x++;
            if (k.qKey.wasPressedThisFrame) yawGoal += 45; if (k.eKey.wasPressedThisFrame) yawGoal -= 45;
            if (pan != default) { goal += Quaternion.Euler(0, yaw, 0) * new Vector3(pan.x, 0, pan.y) * dt * (6 + dist * .55f); steered = Time.unscaledTime; }
            if (m.middleButton.isPressed) { var d = m.delta.ReadValue(); yawGoal += d.x * .22f; yaw = yawGoal; pitch = Mathf.Clamp(pitch - d.y * .12f, 28, 78); steered = Time.unscaledTime; }
            float w = m.scroll.ReadValue().y; if (!pointerOnUi && Mathf.Abs(w) > .01f) { distGoal = Mathf.Clamp(distGoal * (w > 0 ? .88f : 1.135f), 9, 44); steered = Time.unscaledTime; }
            goal.x = Mathf.Clamp(goal.x, 1, 45); goal.z = Mathf.Clamp(goal.z, 0, 41);
        }
        void LateUpdate()
        {
            if (!Cam) return; float dt = Time.unscaledDeltaTime; yawGoal += driftSpeed * dt; float k = 1 - Mathf.Exp(-dt * 6.5f); pos = Vector3.Lerp(pos, goal, k); yaw = Mathf.LerpAngle(yaw, yawGoal, k); dist = Mathf.Lerp(dist, distGoal, k); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); Apply();
        }
        void Apply()
        {
            var r = Quaternion.Euler(pitch, yaw, 0); var j = shake > 0 ? new Vector3(Mathf.PerlinNoise(Time.time * 31, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 29) - .5f, 0) * shake * .7f : default; Cam.transform.SetPositionAndRotation(pos + r * (Vector3.back * dist + Vector3.down * (dist * .024f) + j), r);   // what is looked at sits above the middle, clear of the equipment bar
        }
    }
}

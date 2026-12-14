using UnityEngine;

namespace Architects.Game
{
    /// <summary>Turns a glow quad to the camera at a fixed world size, whatever its parents' scale.</summary>
    sealed class Billboard : MonoBehaviour
    {
        public float Size = 1; Transform cam;
        void LateUpdate() { if (!cam) { if (!Camera.main) return; cam = Camera.main.transform; } transform.rotation = Quaternion.LookRotation(cam.up, -cam.forward); var p = transform.parent.lossyScale; float s = Size * (.92f + .08f * Mathf.PerlinNoise(Time.time * 9, transform.position.x * 5)); transform.localScale = new Vector3(s / p.x, s / p.y, s / p.z); }
    }
}

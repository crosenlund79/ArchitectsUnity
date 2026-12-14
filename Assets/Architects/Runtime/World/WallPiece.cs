using UnityEngine;

namespace Architects.World
{
    /// <summary>A run of wall. The cutaway swaps it for a low stub while the full wall keeps casting shadows.</summary>
    public sealed class WallPiece : MonoBehaviour
    {
        public bool AlongX; public int Level; [Tooltip("Is there a room on the +Z/+X side, on the -Z/-X side")] public bool RoomPlus, RoomMinus;
        [Tooltip("Set for corner posts: which way they face outward")] public Vector2 Corner; public Renderer[] Full, Low;
    }
}

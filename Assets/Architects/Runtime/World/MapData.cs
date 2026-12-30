using UnityEngine;

namespace Architects.World
{
    /// <summary>What the scene builder measured from the placed furniture and trees.</summary>
    public sealed class MapData : ScriptableObject
    {
        public const byte Blocked = 1, Opaque = 2;
        public byte[] Flags = new byte[Layout.W * Layout.H * Layout.Levels];
        public static int Index(int x, int z, int l) => (l * Layout.H + z) * Layout.W + x;
    }
}

using System.Collections.Generic;

namespace Architects.World
{
    /// <summary>Every property that can be investigated. The key is also the name of its scene and of its map asset.</summary>
    public static partial class Sites
    {
        public static readonly Site Farmhouse = BuildFarmhouse(), Chapel = BuildChapel(), Mill = BuildMill(), Hospital = BuildHospital(), Transmitter = BuildTransmitter(), Quarry = BuildQuarry(), Motel = BuildMotel(), Estate = BuildEstate();
        public static readonly IReadOnlyList<Site> All = new[] { Farmhouse, Chapel, Mill, Hospital, Transmitter, Quarry, Motel, Estate };
        public static Site Get(string key) { foreach (var s in All) if (s.Key == key) return s; return Farmhouse; }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Architects.World
{
    /// <summary>
    /// The dollhouse cutaway. Opens the storey being looked at: roofs and upper floors go, walls between the camera and a room drop to stubs.
    /// Hidden structure keeps casting shadows, so light never leaks and never reveals anything the rules would not.
    /// </summary>
    public sealed class HouseView : MonoBehaviour
    {
        [Tooltip("Roof over single-storey parts; open only while the ground floor is.")] public Transform LowRoof;
        public Transform Lower, Upper, Below, Roof, Garage, GarageRoof, Grounds, Trees;
        sealed class Group { public readonly List<Renderer> Structure = new(), Detail = new(); public int Shown = -1; }
        Group lower, upper, roof, lowRoof, garage, garageRoof; Renderer[] land; Terrain ground; int buried = -1; WallPiece[] walls; Renderer[] trees, overhead = System.Array.Empty<Renderer>(); Vector3 wallDir; int wallLevel = -9; bool wallGarage;
        /// <summary>-1 what is under the ground, 0 ground floor open, 1 upper floor open, 2 roof on.</summary>
        public int Level { get; private set; } = 2; public bool GarageOpen { get; private set; }

        void Awake()
        {
            walls = GetComponentsInChildren<WallPiece>(); trees = Trees.GetComponentsInChildren<Renderer>(); var wires = Grounds.Find("Overhead"); if (wires) overhead = wires.GetComponentsInChildren<Renderer>(); lower = Read(Lower); upper = Read(Upper); roof = Read(Roof); if (LowRoof) lowRoof = Read(LowRoof); garage = Read(Garage); garageRoof = Read(GarageRoof); land = Grounds.GetComponentsInChildren<Renderer>(); ground = Grounds.GetComponentInChildren<Terrain>();
            foreach (var w in walls) foreach (var r in w.Low) r.enabled = false;
        }
        static Group Read(Transform t)
        {
            var g = new Group(); var mine = new HashSet<Renderer>(); foreach (var w in t.GetComponentsInChildren<WallPiece>()) foreach (var r in w.GetComponentsInChildren<Renderer>()) mine.Add(r);
            bool isRoof = t.name.Contains("Roof"); foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!mine.Contains(r)) (isRoof || r.name == "Floor" ? g.Structure : g.Detail).Add(r); return g;
        }
        static void Show(Group g, bool on)
        {
            if (g.Shown == (on ? 1 : 0)) return; g.Shown = on ? 1 : 0; foreach (var r in g.Structure) if (r) r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly; foreach (var r in g.Detail) if (r) r.forceRenderingOff = !on;
        }
        /// <summary>For things spawned at play time that belong to a storey.</summary>
        public bool Visible(int level, bool inGarage, bool outdoors) => Level < 0 || level == Layout.Below ? Level < 0 && level == Layout.Below : inGarage ? GarageOpen : outdoors || Level >= level && Level < 2;

        public bool HasBelow => Layout.Site.Cellar != null;
        /// <summary>The lowest storey there is to look at.</summary>
        public int Lowest => HasBelow ? -1 : 0;
        /// <summary>Which view opens the storey a cell is on.</summary>
        public static int ViewOf(int l) => Layout.Height(l);
        Color sky, side, under0;
        void Bury(bool under)
        {   // looking under the ground: the property above goes away and only the rooms down there are left
            if (buried == (under ? 1 : 0)) return; if (buried < 0) (sky, side, under0) = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor); float lift = under ? 2.1f : 1; RenderSettings.ambientSkyColor = sky * lift; RenderSettings.ambientEquatorColor = side * lift; RenderSettings.ambientGroundColor = under0 * lift; buried = under ? 1 : 0; if (Below) Below.gameObject.SetActive(under); foreach (var r in land) if (r) r.forceRenderingOff = under; foreach (var r in trees) if (r) r.forceRenderingOff = under; if (ground) ground.enabled = !under;
        }
        public void Set(int level, bool garageOpen) { if (level < 0 && !HasBelow) level = 0; Bury(level < 0); Level = level; GarageOpen = garageOpen; Show(upper, level == 1); Show(lower, level >= 0); Show(roof, level == 2); if (lowRoof != null) Show(lowRoof, level >= 1); Show(garage, level >= 0); Show(garageRoof, level >= 0 && !garageOpen); wallLevel = -9; }

        public void UpdateFor(Camera cam, Vector3 focus)
        {
            var dir = cam.transform.forward; dir.y = 0; dir.Normalize(); if (wallLevel == Level && wallGarage == GarageOpen && Vector3.Dot(dir, wallDir) > .9995f) { } else { wallDir = dir; wallLevel = Level; wallGarage = GarageOpen; Walls(dir); }
            // trees between the camera and what it looks at become shadows
            var a = cam.transform.position; var b = focus + Vector3.up; var ab = b - a; float len = ab.magnitude; ab /= len;
            foreach (var o in overhead)
            {   // poles and wires near the line of sight vanish altogether; only the picture changes, never what anybody can see
                var bb = o.bounds; bb.Expand(new Vector3(9, 3, 1)); bool hide = bb.IntersectRay(new Ray(a, ab), out float d) && d < len || (a.z - bb.center.z) * (b.z - bb.center.z) < 0 && Mathf.Abs(Mathf.Lerp(a.x, b.x, (bb.center.z - a.z) / (b.z - a.z)) - bb.center.x) < bb.extents.x + 6; if (o.forceRenderingOff != hide) o.forceRenderingOff = hide;
            }
            foreach (var t in trees)
            {
                var p = t.transform.position; float along = Mathf.Clamp(Vector3.Dot(p + Vector3.up * 4 - a, ab), 0, len + 3); var q = a + ab * along; float d = new Vector2(p.x - q.x, p.z - q.z).magnitude; bool hide = d < (t.shadowCastingMode == ShadowCastingMode.On ? 4.2f : 5f) && along < len + 2.5f && q.y < 15;
                var m = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; if (t.shadowCastingMode != m) t.shadowCastingMode = m;
            }
        }

        /// <summary>Rises whenever the cutaway swaps walls, so things fixed to a wall can follow.</summary>
        public int WallVersion { get; private set; }
        public static bool Cut(WallPiece w) => w && w.Full.Length > 0 && w.Full[0].shadowCastingMode == ShadowCastingMode.ShadowsOnly;
        public WallPiece WallAt(Vector3 p, Vector3 normal)
        {
            WallPiece best = null; float bd = .5f; bool x = Mathf.Abs(normal.z) > .5f; foreach (var w in walls) { if (w.AlongX != x || w.Corner != default || w.Full.Length == 0) continue; float d = Mathf.Sqrt(w.Full[0].bounds.SqrDistance(p)); if (d < bd) { bd = d; best = w; } } return best;
        }

        void Walls(Vector3 dir)
        {
            WallVersion++;
            foreach (var w in walls)
            {
                bool gar = w.transform.parent == Garage, gone = Level < 0 ? w.Level >= 0 : !gar && Level < w.Level, open = gar ? GarageOpen && Level >= 0 : Level == w.Level; float along = w.AlongX ? dir.z : dir.x; bool cut;
                if (w.Corner != default) cut = Vector2.Dot(w.Corner, new Vector2(dir.x, dir.z)) < .35f; else cut = along > .12f ? w.RoomPlus : along < -.12f ? w.RoomMinus : w.RoomPlus && w.RoomMinus;   // a wall is cut when there is a room behind it
                bool full = !gone && !(open && cut), low = !gone && open && cut;
                foreach (var r in w.Full) { r.shadowCastingMode = full ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly; foreach (Transform c in r.transform) foreach (var cr in c.GetComponentsInChildren<Renderer>()) cr.forceRenderingOff = !full; }
                foreach (var r in w.Low) r.enabled = low;
            }
        }
    }
}

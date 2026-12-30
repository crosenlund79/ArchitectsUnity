using Architects.World;
using Architects.Tactics;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>The name of the room under the pointer, lettered on its floor for a moment. One room at a time, and only until it has been read.</summary>
    public sealed class RoomLabel : MonoBehaviour
    {
        const float Delay = .22f, Hold = 2.4f, In = .35f, Out = .9f;
        TextMesh text; MeshRenderer face; Material mat; float since; string room;

        public static RoomLabel Make(ViewAssets a, Transform parent)
        {
            if (!a.FloorText || !a.Lettering) return null; var g = new GameObject("Room label"); g.transform.SetParent(parent, false); var l = g.AddComponent<RoomLabel>(); var t = l.text = g.AddComponent<TextMesh>(); t.font = a.Lettering; t.fontSize = 160; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.richText = false;
            l.mat = new Material(a.FloorText) { hideFlags = HideFlags.DontSave }; var r = l.face = g.GetComponent<MeshRenderer>(); r.sharedMaterial = l.mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false; return l;
        }
        /// <summary>Called every frame with the cell under the pointer, or null.</summary>
        public void Hover(Cell? c, float cameraYaw)
        {
            string key = null; char r = ' '; if (c is { } q) { r = Layout.RoomAt(q.X, q.Z, q.L); if (r is not (' ' or '.' or 'R' or 'v' or '~')) key = $"{r}{q.L}"; }
            if (key != room) { room = key; since = 0; if (key != null) Place(r, c.Value.L, cameraYaw); }
        }
        void Place(char r, int l, float cameraYaw)
        {
            Vector2 lo = new(99, 99), hi = default; for (int x = 0; x < TacticalMap.W; x++) for (int z = 0; z < TacticalMap.H; z++) if (Layout.RoomAt(x, z, l) == r) { lo = Vector2.Min(lo, new Vector2(x, z)); hi = Vector2.Max(hi, new Vector2(x + 1, z + 1)); }
            var mid = (lo + hi) / 2; var size = hi - lo; float yaw = Mathf.Round(cameraYaw / 90) * 90; bool turned = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > .5f; float wide = turned ? size.y : size.x, deep = turned ? size.x : size.y;
            Cell cell = default; float best = 1e9f; for (int x = (int)lo.x; x < hi.x; x++) for (int z = (int)lo.y; z < hi.y; z++) { float d = (new Vector2(x + .5f, z + .5f) - mid).sqrMagnitude; if (d < best && Layout.RoomAt(x, z, l) == r) { best = d; cell = new Cell(x, z, l); } }
            if (best > 1) mid = new Vector2(cell.X + .5f, cell.Z + .5f); text.text = Layout.NameOf(cell).ToUpperInvariant(); text.characterSize = .1f; float per = Mathf.Max(.1f, Width()); float k = Mathf.Min(wide * .8f / per, 1.15f / 1.6f, deep * .5f / 1.6f); text.characterSize = .1f * Mathf.Max(k, .28f);
            transform.SetPositionAndRotation(new Vector3(mid.x, Layout.FloorY(cell) + .06f, mid.y), Quaternion.Euler(90, yaw, 0));
        }
        float Width() { float w = 0; text.font.RequestCharactersInTexture(text.text, text.fontSize, text.fontStyle); mat.mainTexture = text.font.material.mainTexture; foreach (char ch in text.text) if (text.font.GetCharacterInfo(ch, out var i, text.fontSize, text.fontStyle)) w += i.advance; return w * .1f * text.characterSize; }
        void Update()
        {
            since += Time.unscaledDeltaTime; float t = since - Delay; float want = room != null && t > 0 ? t < In ? t / In : t < In + Hold ? 1 : Mathf.Clamp01(1 - (t - In - Hold) / Out) : 0;
            face.enabled = want > .001f; if (face.enabled) { mat.mainTexture = text.font.material.mainTexture; mat.SetColor("_Color", new Color(.93f, .87f, .73f, .82f * Mathf.SmoothStep(0, 1, want))); }
        }
    }
}

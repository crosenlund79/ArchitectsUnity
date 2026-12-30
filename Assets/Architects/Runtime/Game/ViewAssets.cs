using System;
using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>Everything the presentation instantiates at run time. Filled in by the editor build step "3 Build Presentation".</summary>
    public sealed class ViewAssets : ScriptableObject
    {
        [Serializable] public struct NamedPrefab { public string Name; public GameObject Prefab; }
        [Serializable] public struct NamedTexture { public string Name; public Texture2D Texture; }
        [Serializable] public struct NamedClip { public string Name; public AudioClip Clip; }

        public MissionConfig Config; [Tooltip("What the scene builder measured, one per site; named <Site>Map.")] public List<MapData> Maps = new();
        [Tooltip("The illustrated cardboard figures, by name (Ruth, Farmer, Werewolf).")] public List<Token> Tokens = new();
        public Shader Fx, Card, FloorText; [Tooltip("The lettering of room names.")] public Font Lettering; public Material TokenBase;
        public List<NamedPrefab> Props = new(); public List<NamedTexture> Textures = new(); public List<NamedClip> Sounds = new();
        public PanelSettings Panel; public StyleSheet Style; public Texture2D Logo, Splash;
        Dictionary<string, GameObject> props; Dictionary<string, Texture2D> textures; Dictionary<string, Token> tokens; Dictionary<string, Material> fx;

        public MapData Map(Site s) => Maps.Find(m => m && m.name == s.Key + "Map");
        public static ViewAssets Load() => Resources.Load<ViewAssets>("ViewAssets");
        public Texture2D Texture(string n) { if (textures == null) { textures = new(); foreach (var t in Textures) textures[t.Name] = t.Texture; } return textures.TryGetValue(n, out var r) ? r : null; }
        public bool Token(string n, out Token t) { if (tokens == null) { tokens = new(); foreach (var k in Tokens) if (k.Mesh && k.Front && k.Back) tokens[k.Name] = k; } return tokens.TryGetValue(n, out t); }
        public Texture2D Face(string avatar) => Token(avatar, out var t) ? t.Portrait : null;
        public Texture2D Portrait(Catalog.Person p) => Face(p.Avatar);

        /// <summary>Instantiates a prop; an absent one becomes an empty object so nothing can stall on missing art.</summary>
        public GameObject Prop(string n, Transform parent)
        {
            if (props == null) { props = new(); foreach (var p in Props) props[p.Name] = p.Prefab; }
            if (props.TryGetValue(n, out var r) && r) return Instantiate(r, parent); Debug.LogWarning("Missing prop " + n); var g = new GameObject(n); g.transform.SetParent(parent, false); return g;
        }
        /// <summary>Shared unlit effect material, keyed by texture and look. additive: light; otherwise ordinary transparency.</summary>
        public Material FxMat(string texture, Color c, bool additive, bool through = false, bool cone = false, float offset = -1)
        {
            fx ??= new(); string key = $"{texture}{c}{additive}{through}{cone}{offset}"; if (fx.TryGetValue(key, out var m) && m) return m; m = new Material(Fx) { name = key, hideFlags = HideFlags.DontSave }; var t = texture != null ? Texture(texture) : null; if (t) m.mainTexture = t;
            m.SetColor("_Color", c); m.SetFloat("_Src", 5); m.SetFloat("_Dst", additive ? 1 : 10); m.SetFloat("_ZTest", through ? 8 : 4); m.SetFloat("_Cone", cone ? 1 : 0); m.SetFloat("_Offset", offset); m.enableInstancing = true; return fx[key] = m;
        }
    }
}

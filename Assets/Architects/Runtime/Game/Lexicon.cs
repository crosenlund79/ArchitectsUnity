using System;
using Architects.Knowledge;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Architects.Game
{
    /// <summary>
    /// The compendium's words, wherever the game says them: coloured by what they are, underlined, explained on hovering and opened on clicking.
    /// Texts in a tooltip are only tinted, since nobody can reach into one.
    /// </summary>
    static class Lexicon
    {
        public static Compendium Book; public static Action<string> Open; public static ViewAssets Art;
        public static string Tint(string text) => Book?.Words.Link(text, true) ?? text;
        /// <summary>A text whose words can be followed. Dark is for light letters on a dark panel; skip is the article being read.</summary>
        public static Label Say(this VisualElement p, string text, string cls, bool dark = false, string skip = null)
        {
            string s = Book?.Words.Link(text, dark, skip) ?? text; var l = p.Text(s, cls); if (string.IsNullOrEmpty(s) || !s.Contains("<link=")) return l; string on = null; l.pickingMode = PickingMode.Position;
            l.RegisterCallback<PointerOverLinkTagEvent>(e => { on = e.linkID; string id = on; Tooltip.At(l, e.position, b => Card(b, id)); }); l.RegisterCallback<PointerOutLinkTagEvent>(_ => { on = null; Tooltip.Hide(l); });
            l.RegisterCallback<ClickEvent>(e => { if (on == null) return; e.StopPropagation(); Tooltip.Hide(l); Open?.Invoke(on); }); l.RegisterCallback<PointerLeaveEvent>(_ => { on = null; Tooltip.Hide(l); }); l.RegisterCallback<DetachFromPanelEvent>(_ => Tooltip.Hide(l)); return l;
        }
        /// <summary>One term in a sentence: what it is, and that there is more.</summary>
        public static void Card(VisualElement b, string id)
        {
            if (Book?.Get(id) is not { } a) return; var r = b.Box("row tip-term"); if (Art) r.Icon(Art, a.Icon, "tip-term-icon"); var t = r.Box("tip-term-text"); t.Text(a.Title, "tip-title"); t.Text($"<color={Glossary.Ink(a.Shelf, true)}>{Compendium.Name(a.Shelf)}</color>", "tip-shelf"); b.Text(a.Short, "tip-text"); b.Text("Click to read more", "tip-cost");
        }
        /// <summary>A button that opens an article.</summary>
        public static VisualElement Reference(this VisualElement p, string id, string cls)
        {
            if (Book?.Get(id) is not { } a) return null; var b = p.Press(null, cls, () => Open?.Invoke(id)); if (Art) b.Icon(Art, a.Icon, "ref-icon"); b.Text($"<color={Glossary.Ink(a.Shelf, false)}><u>{a.Title}</u></color>", "ref-text"); return b.Hover(t => Card(t, id));
        }
    }
}

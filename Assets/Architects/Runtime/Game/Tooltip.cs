using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>What an icon means, on hovering it. One at a time, kept on the screen, gone when the pointer leaves.</summary>
    static class Tooltip
    {
        static VisualElement box, owner;
        public static T Hover<T>(this T e, string title, string text = null) where T : VisualElement => e.Hover(b => { if (title != null) b.Text(title, "tip-title"); if (!string.IsNullOrEmpty(text)) b.Text(Lexicon.Tint(text), "tip-text"); });
        /// <summary>Fills the box each time it is shown, so it always describes things as they are.</summary>
        public static T Hover<T>(this T e, Action<VisualElement> fill) where T : VisualElement
        {
            e.pickingMode = PickingMode.Position; e.RegisterCallback<PointerEnterEvent>(_ => Show(e, fill)); e.RegisterCallback<PointerLeaveEvent>(_ => Hide(e)); e.RegisterCallback<DetachFromPanelEvent>(_ => Hide(e)); return e;
        }
        /// <summary>Every sentence in a tooltip has the compendium's colours, whoever wrote it.</summary>
        static readonly Action<Label> Ink = l => { if ((l.ClassListContains("tip-text") || l.ClassListContains("tip-fine") || l.ClassListContains("tip-no") || l.ClassListContains("tip-title")) && !l.text.Contains("<link=") && !l.text.Contains("<color=")) l.text = Lexicon.Tint(l.text); };
        /// <summary>For a word inside a text: beside the pointer instead of beside the whole text.</summary>
        public static void At(VisualElement e, Vector2 pointer, Action<VisualElement> fill) => Show(e, fill, new Rect(pointer.x - 6, pointer.y - 14, 12, 28));
        public static void Hide(VisualElement e) { if (owner != e) return; box?.RemoveFromHierarchy(); box = owner = null; }
        static void Show(VisualElement e, Action<VisualElement> fill, Rect? spot = null)
        {
            box?.RemoveFromHierarchy(); var root = e; while (root.parent != null && !root.ClassListContains("root")) root = root.parent; owner = e; var b = box = root.Box("tooltip"); fill(b); b.Query<Label>().ForEach(Ink); b.style.visibility = Visibility.Hidden; if (b.childCount == 0) { Hide(e); return; }
            b.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (owner != e || e.panel == null) return; var at = spot ?? e.worldBound; var all = root.worldBound; float w = b.layout.width, h = b.layout.height, x = at.center.x - all.x - w / 2, y = at.yMin - all.y - h - 10; if (y < 8) y = at.yMax - all.y + 10;
                if (y + h > all.height - 8) { y = Mathf.Clamp(at.center.y - all.y - h / 2, 8, all.height - h - 8); x = at.xMin - all.x > all.width / 2 ? at.xMin - all.x - w - 10 : at.xMax - all.x + 10; }
                b.style.left = Mathf.Clamp(x, 8, all.width - w - 8); b.style.top = y; b.style.visibility = Visibility.Visible;
            });
        }
    }
}

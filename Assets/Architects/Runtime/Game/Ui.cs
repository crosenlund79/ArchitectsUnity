using System;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>Terse helpers for building UI Toolkit trees in code. Looks live in UI/Architects.uss.</summary>
    static class Ui
    {
        public static VisualElement Box(this VisualElement p, string cls, PickingMode pick = PickingMode.Ignore) { var e = new VisualElement { pickingMode = pick }; foreach (var c in cls.Split(' ')) e.AddToClassList(c); p.Add(e); return e; }
        public static Label Text(this VisualElement p, string text, string cls) { var e = new Label(text) { pickingMode = PickingMode.Ignore }; foreach (var c in cls.Split(' ')) e.AddToClassList(c); p.Add(e); return e; }
        public static VisualElement Press(this VisualElement p, string text, string cls, Action act) { var e = p.Box("press " + cls, PickingMode.Position); if (text != null) e.Text(text, "press-text"); e.RegisterCallback<ClickEvent>(_ => act()); return e; }
        public static ScrollView Scroll(this VisualElement p, string cls) { var v = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 400 }; v.AddToClassList("scroll"); foreach (var c in cls.Split(' ')) v.AddToClassList(c); p.Add(v); return v; }
        public static void Show(this VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
    }
}

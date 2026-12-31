// Real mouse on a highlighted word: sweeps the pointer over the first visible text that has a link until its card appears, then clicks. Reports the card and the article that opened.
using System.Linq; using Architects.Game; using UnityEngine; using UnityEngine.UIElements; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
var app = Object.FindAnyObjectByType<App>(); var root = app.GetComponent<UIDocument>().rootVisualElement; var m = Mouse.current; var size = root.worldBound.size;
var texts = root.Query<TextElement>().ToList().Where(t => t.text != null && t.text.Contains("<link=") && t.worldBound.width > 0 && root.panel.Pick(t.worldBound.center) == t).ToList(); if (texts.Count == 0) return "no linked text is visible";
foreach (var e in texts.Take(3)) for (float y = e.worldBound.y + 9; y < e.worldBound.yMax; y += 14) for (float x = e.worldBound.x + 4; x < e.worldBound.xMax; x += 16)
{
    Vector2 p = new(x / size.x * Screen.width, (1 - y / size.y) * Screen.height); InputSystem.QueueStateEvent(m, new MouseState { position = p }); int f = Time.frameCount; await Wait.Until(() => Time.frameCount > f + 2);
    var tip = root.Q(className: "tip-term"); if (tip == null) continue; f = Time.frameCount; await Wait.Until(() => Time.frameCount > f + 10); var words = string.Join(" / ", tip.parent.Query<TextElement>().ToList().Select(t => t.text));
    InputSystem.QueueStateEvent(m, new MouseState { position = p, buttons = 1 }); f = Time.frameCount; await Wait.Until(() => Time.frameCount > f + 2); InputSystem.QueueStateEvent(m, new MouseState { position = p }); f = Time.frameCount; await Wait.Until(() => Time.frameCount > f + 4); return $"in \"{e.text[..Mathf.Min(60, e.text.Length)]}\" card: {words} | open: {app.Reader.IsOpen}, back stack to {app.Reader.At}";
}
return "no card appeared over " + texts.Count + " linked texts";

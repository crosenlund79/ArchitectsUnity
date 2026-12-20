using System;
using System.Collections;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>One short scene played over and over by the same tokens, in the farmhouse and in its voxel copy, from the same camera. For judging the look; no rules run.</summary>
    public sealed class Comparison : MonoBehaviour
    {
        static readonly Vector3 Away = new(300, 0, 0); CameraRig rig; SoundStage sound; GameObject voxels; Transform stage; Standee ruth, tomas, beast; Light beam; Label where, note; VisualElement ui; bool inVoxels;

        public static Comparison Make(App app, MissionView view, VisualElement layer, Action back)
        {
            var c = new GameObject("Comparison").AddComponent<Comparison>(); var a = app.Assets; c.rig = view.Rig; c.sound = app.Sound; c.voxels = VoxelHall.Make(a, Away); c.stage = new GameObject("Stage").transform; c.stage.SetParent(c.transform, false);
            c.ruth = Standee.Make(a, "Ruth", c.stage); c.tomas = Standee.Make(a, "Tomas", c.stage); c.beast = Standee.Make(a, "Farmer", c.stage); foreach (var s in new[] { c.ruth, c.tomas, c.beast }) s.FillLight(.12f); c.tomas.Layer(1);
            c.beam = new GameObject("Beam").AddComponent<Light>(); c.beam.transform.SetParent(c.stage, false); c.beam.type = LightType.Spot; c.beam.spotAngle = 60; c.beam.innerSpotAngle = 14; c.beam.range = 15; c.beam.intensity = 55; c.beam.color = new Color(1, .94f, .82f); c.beam.shadows = LightShadows.Soft; c.beam.cookie = a.Texture("flashlight_cookie"); LightLayers.Torch(c.beam, 1);
            c.ui = layer.Box("compare"); c.where = c.ui.Text("", "compare-title"); c.note = c.ui.Text("", "compare-text"); var r = c.ui.Box("row"); r.Press("Switch surroundings  Space", "big", c.Switch); r.Press("Back to the menu", "big plain", back);
            view.House.Set(0, false); c.rig.Drift(0); c.rig.Shift = default; c.rig.Jump(new Vector3(21.2f, .3f, 17.5f), 22, 12, 42); c.Say(); c.StartCoroutine(c.Play()); return c;
        }
        void Say() { where.text = inVoxels ? "Voxel hall" : "The farmhouse"; note.text = "The same tokens, lamps and camera. " + (inVoxels ? "Surroundings in four-centimetre voxels." : "Surroundings as they are in the game."); }
        public void Switch() { inVoxels = !inVoxels; var to = inVoxels ? Away : Vector3.zero; stage.position = to; rig.Carry(to); Say(); sound.Ui("ui/click", .4f); }
        public void Close() { rig.Carry(default); Destroy(voxels); ui.RemoveFromHierarchy(); Destroy(gameObject); }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Switch(); rig.Steer(false); var t = tomas.transform;
            beam.transform.SetPositionAndRotation(t.position + Quaternion.Euler(0, tomas.Heading, 0) * new Vector3(.2f, 1.2f, .34f), Quaternion.Euler(7, tomas.Heading, 0));
        }

        static float One() => 1;
        static void Put(Standee s, float x, float z, float heading) { s.transform.localPosition = new Vector3(x, .18f, z); s.Heading = heading; s.Snap(); }
        static float Towards(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        IEnumerator Go(Standee s, float x, float z, float pace, float lean, string step, Action<Vector3> each = null)
        {
            var to = new Vector3(x, .18f, z); var d = to - s.transform.localPosition; s.Heading = Towards(d); s.Lean(d, lean); float foot = 0;
            while ((to - s.transform.localPosition).sqrMagnitude > .0004f)
            {
                float m = Time.deltaTime * pace; s.transform.localPosition = Vector3.MoveTowards(s.transform.localPosition, to, m); s.Step(m, 1); foot += m; if (foot > .95f) { foot = 0; sound.At(step, s.transform.position, .6f); } each?.Invoke(d.normalized); yield return null;
            }
            s.Lean(default, 0);
        }
        IEnumerator Play()
        {
            while (true)
            {
                beast.Show("Farmer"); foreach (var s in new[] { ruth, tomas, beast }) { s.Fall(false); s.Along = null; } Put(beast, 21.1f, 18.9f, 180); Put(ruth, 20.75f, 16.6f, 10); Put(tomas, 21.6f, 15.9f, 345); yield return new WaitForSeconds(2.5f);
                // it changes
                sound.At("wolf/change", beast.transform.position, .9f, 1, 40); yield return beast.Transform("Werewolf", One, () => { sound.At("wolf/roar", beast.transform.position, .9f, 1, 50); rig.Shake(.5f); ruth.Tremble(.5f); tomas.Tremble(.4f); }); yield return new WaitForSeconds(1);
                // attack, capture and dragging
                yield return Go(beast, 20.95f, 17.8f, 3.2f, 10, "wolf/step"); beast.Strike(ruth.transform.position, .8f); sound.At("wolf/attack", beast.transform.position, .9f, 1, 40); yield return new WaitForSeconds(.32f); ruth.Hit(beast.transform.position); rig.Shake(.5f); yield return new WaitForSeconds(.4f); ruth.Fall(true, 76); sound.At("capture/struggle", ruth.transform.position, .8f, 1, 34);
                void Trail(Vector3 d) { ruth.transform.localPosition = Vector3.Lerp(ruth.transform.localPosition, beast.transform.localPosition - d * 1.5f, 1 - Mathf.Exp(-Time.deltaTime * 9)); ruth.Along = Towards(-d); ruth.Tremble(.3f); }
                sound.At("capture/drag", ruth.transform.position, .9f, 1, 30); yield return Go(beast, 21.2f, 19.5f, 1.5f, 7, "wolf/step", Trail); beast.Heading = 200; yield return new WaitForSeconds(.8f);
                // rescue
                yield return Go(tomas, 21.65f, 18.4f, 2.6f, 4, "step/wood"); var to = beast.transform.position - tomas.transform.position; tomas.Heading = Towards(to); tomas.Lean(to, 8); yield return new WaitForSeconds(.5f);
                sound.At("capture/freed", beast.transform.position, 1, 1, 40); beast.Hit(tomas.transform.position); ruth.Along = null; ruth.Fall(false); yield return Go(ruth, 20.75f, 17, 2.2f, 0, "step/wood"); ruth.Heading = 10; tomas.Lean(default, 0); yield return new WaitForSeconds(.9f);
                // defeat
                sound.At("counter/revolver", tomas.transform.position, .9f, 1, 50); tomas.Push(-to, 60); beast.Hit(tomas.transform.position); sound.At("wolf/death", beast.transform.position, .9f, 1, 50); yield return new WaitForSeconds(.5f);
                yield return beast.Transform("Farmer", One, null); beast.Fall(true); yield return new WaitForSeconds(.9f); sound.At("token/fall", beast.transform.position, .9f); yield return new WaitForSeconds(3.5f);
            }
        }
    }
}

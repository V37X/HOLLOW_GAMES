using System.Collections.Generic;
using HollowLiving.Builder;
using HollowLiving.Core;
using HollowLiving.Living;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.Builder
{
    public sealed class StructureEditor : MonoBehaviour
    {
        private ApartmentWorld world;
        private Transform aim;
        private InputAction point, door, window, erase, finish, surface, cancel, save, undo, height;
        private readonly Stack<string> history = new Stack<string>();
        private Vector2? first;
        private bool floorFinish;
        private float wallHeight = 3;
        private int palette;
        private readonly Color[] colors = { new Color(.85f,.82f,.76f), new Color(.38f,.52f,.6f), new Color(.55f,.39f,.25f), new Color(.67f,.72f,.61f) };
        public string Hint => first.HasValue ? "Choose wall end | B cancel" : "Trigger wall | Grip door/window | A finish | B view | Left A erase";
        public void SetAim(Transform origin) { aim = origin; }
        private void Awake()
        {
            world = GetComponent<ApartmentWorld>();
            point = Button("<XRController>{RightHand}/triggerPressed", "<Mouse>/leftButton"); point.AddBinding("<HandInteraction>{RightHand}/pointerActivated");
            door = Button("<XRController>{RightHand}/gripPressed", "<Keyboard>/d");
            window = Button("<XRController>{LeftHand}/gripPressed", "<Keyboard>/w");
            erase = Button("<XRController>{LeftHand}/primaryButton", "<Keyboard>/delete");
            finish = Button("<XRController>{RightHand}/primaryButton", "<Keyboard>/c");
            surface = Button("<XRController>{LeftHand}/triggerPressed", "<Keyboard>/f");
            cancel = Button("<XRController>{RightHand}/secondaryButton", "<Keyboard>/escape");
            save = Button("<XRController>{LeftHand}/secondaryButton", "<Keyboard>/s");
            undo = Button("<XRController>{RightHand}/thumbstickClicked", "<Keyboard>/z");
            height = new InputAction("Wall height", InputActionType.Value, "<XRController>{RightHand}/thumbstick/y");
            height.AddBinding("<Keyboard>/upArrow").WithProcessor("scale(factor=1)");
        }
        private static InputAction Button(string path, string key)
        { var a = new InputAction(type: InputActionType.Button, binding: path); a.AddBinding(key); return a; }
        private InputAction[] Actions() => new[] { point, door, window, erase, finish, surface, cancel, save, undo, height };
        private void OnEnable() { foreach (var a in Actions()) a?.Enable(); }
        private void OnDisable() { foreach (var a in Actions()) a?.Disable(); first = null; }
        private void OnDestroy() { foreach (var a in Actions()) a?.Dispose(); }
        private void Remember() { if (history.Count >= 20) history.Clear(); history.Push(JsonUtility.ToJson(world.Current)); }
        private void Apply() { world.ReplacePlan(world.Current); }
        private void Update()
        {
            if (world == null || world.Current == null) return;
            if (save.WasPressedThisFrame()) world.SaveCurrent();
            if (undo.WasPressedThisFrame() && history.Count > 0) { world.ReplacePlan(JsonUtility.FromJson<ApartmentPlan>(history.Pop())); first = null; }
            if (cancel.WasPressedThisFrame())
            {
                if (first.HasValue) first = null;
                else { Remember(); world.Current.viewStyle = (world.Current.viewStyle + 1) % 3; Apply(); }
            }
            if (surface.WasPressedThisFrame()) floorFinish = !floorFinish;
            if (finish.WasPressedThisFrame())
            {
                Remember(); palette = (palette + 1) % colors.Length;
                if (floorFinish) world.Current.floorColor = colors[palette]; else world.Current.wallColor = colors[palette];
                Apply();
            }
            wallHeight = Mathf.Clamp(wallHeight + height.ReadValue<float>() * Time.deltaTime, 2, 5);
            Transform origin = aim != null ? aim : Camera.main != null ? Camera.main.transform : transform;
            var ray = new Ray(origin.position, origin.forward);
            if (!Physics.Raycast(ray, out var hit, 15f) || hit.collider.GetComponent<ApartmentFloor>() == null) return;
            Vector3 local = transform.InverseTransformPoint(hit.point);
            var p = new Vector2(local.x, local.z);
            if (point.WasPressedThisFrame())
            {
                if (!first.HasValue) first = p;
                else if (Vector2.Distance(first.Value, p) >= .3f)
                { Remember(); world.Current.walls.Add(new WallSegment { start = first.Value, end = p, height = wallHeight }); first = null; Apply(); }
            }
            int index = NearestWall(p, out float offset);
            if (index < 0) return;
            if (erase.WasPressedThisFrame()) { Remember(); world.Current.walls.RemoveAt(index); Apply(); return; }
            if (door.WasPressedThisFrame() || window.WasPressedThisFrame())
            {
                var wall = world.Current.walls[index];
                bool isWindow = window.WasPressedThisFrame();
                float width = isWindow ? 1.5f : 1f, length = Vector2.Distance(wall.start, wall.end);
                float start = Mathf.Clamp(offset - width * .5f, 0, Mathf.Max(0, length - width));
                if (length < width || wall.height < 2.2f) return;
                if (wall.openings == null) wall.openings = new List<WallOpening>();
                foreach (var o in wall.openings) if (o != null && start < o.offset + o.width && start + width > o.offset) return;
                Remember(); wall.openings.Add(new WallOpening { offset = start, width = width, height = isWindow ? 1.2f : 2.2f, sill = isWindow ? 1 : 0 }); Apply();
            }
        }
        private int NearestWall(Vector2 point, out float offset)
        {
            int best = -1; float distance = .8f; offset = 0;
            for (int i = 0; i < world.Current.walls.Count; i++)
            {
                var w = world.Current.walls[i]; if (w == null) continue;
                var d = w.end - w.start; if (d.sqrMagnitude < .001f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(point - w.start, d) / d.sqrMagnitude);
                float dist = Vector2.Distance(point, w.start + t*d);
                if (dist < distance) { best = i; distance = dist; offset = t*d.magnitude; }
            }
            return best;
        }
    }
}

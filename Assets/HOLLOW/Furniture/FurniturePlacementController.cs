using System;
using System.Collections.Generic;
using HollowLiving.Builder;
using HollowLiving.Core;
using HollowLiving.Living;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.Furniture
{
    [RequireComponent(typeof(ApartmentWorld))]
    public sealed class FurniturePlacementController : MonoBehaviour
    {
        [SerializeField] private FurnitureCatalog catalog;
        [SerializeField] private Transform aimOrigin;
        [SerializeField] private float range = 12f;
        [SerializeField] private float turnSpeed = 90f;
        [SerializeField] private float scaleSpeed = 0.6f;
        private ApartmentWorld world;
        private FurnitureDefinition[] entries;
        private GameObject shown, preview;
        private FurniturePlacement editing;
        private int index;
        private float angle, scale = 1f;
        private readonly Dictionary<string, FurniturePlacement> placements = new Dictionary<string, FurniturePlacement>();
        private InputAction confirm, select, next, cancel, save, remove, stick, recolor;
        private int colorIndex = -1;
        private static readonly Color[] Colors = { Color.white, new Color(.2f,.35f,.5f), new Color(.48f,.28f,.13f), new Color(.22f,.4f,.25f), new Color(.65f,.25f,.2f) };
        public void SetAimOrigin(Transform origin) { aimOrigin = origin; }
        private TextMesh status;
        private LineRenderer pointer;
        private Material pointerMaterial;
        private bool canPlace, editingEnabled;
        public void SetEditing(bool value)
        {
            editingEnabled = value;
            if (!value)
            {
                ResetPreview();
                if (pointer != null) Destroy(pointer.gameObject);
                if (pointerMaterial != null) Destroy(pointerMaterial);
                if (status != null) Destroy(status.gameObject);
                pointer = null; pointerMaterial = null; status = null;
            }
        }
        private Vector3 position;

        private void Awake()
        {
            world = GetComponent<ApartmentWorld>();
            entries = catalog != null && catalog.entries != null && catalog.entries.Length > 0 ? catalog.entries : StarterFurniture.Create();
            confirm = Button("<XRController>{RightHand}/triggerPressed", "<Mouse>/leftButton"); confirm.AddBinding("<HandInteraction>{RightHand}/pointerActivated");
            select = Button("<XRController>{RightHand}/gripPressed", "<Keyboard>/e"); select.AddBinding("<HandInteraction>{RightHand}/graspFirm");
            next = Button("<XRController>{LeftHand}/primaryButton", "<Keyboard>/tab");
            cancel = Button("<XRController>{RightHand}/secondaryButton", "<Keyboard>/escape");
            save = Button("<XRController>{LeftHand}/secondaryButton", "<Keyboard>/s");
            remove = Button("<XRController>{LeftHand}/gripPressed", "<Keyboard>/delete");
            recolor = Button("<XRController>{RightHand}/primaryButton", "<Keyboard>/c");
            stick = new InputAction("Furniture transform", InputActionType.Value, "<XRController>{RightHand}/thumbstick");
            stick.AddCompositeBinding("2DVector").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow");
        }

        private static InputAction Button(string binding, string fallback)
        {
            var action = new InputAction(type: InputActionType.Button, binding: binding);
            action.AddBinding(fallback);
            return action;
        }

        private void OnEnable()
        {
            if (world == null) return;
            world.PlanChanged += Rebuild;

            foreach (var action in Actions()) action?.Enable();
            Rebuild();
        }

        private void OnDisable()
        {
            if (world != null) world.PlanChanged -= Rebuild;
            foreach (var action in Actions()) action?.Disable();
            if (preview != null) Destroy(preview);
            if (status != null) Destroy(status.gameObject);
            if (pointer != null) Destroy(pointer.gameObject);
            if (pointerMaterial != null) Destroy(pointerMaterial);
        }

        private void OnDestroy() { foreach (var action in Actions()) action?.Dispose(); }
        private IEnumerable<InputAction> Actions() => new[] { confirm, select, next, cancel, save, remove, stick, recolor };

        private void Update()
        {
            if (!editingEnabled || world.Current == null || entries.Length == 0) return;
            if (pointer == null) CreatePointer();
            if (next.WasPressedThisFrame()) { index = (index + 1) % entries.Length; ResetPreview(); }
            if (cancel.WasPressedThisFrame()) ResetPreview();
            if (recolor.WasPressedThisFrame()) { colorIndex = (colorIndex + 1) % Colors.Length; DestroyPreview(); }
            if (save.WasPressedThisFrame()) { world.SaveCurrent(); SetStatus("Apartment saved"); }
            if (remove.WasPressedThisFrame() && editing != null) { world.RemoveFurniture(editing); ResetPreview(); }
            var ray = GetRay();
            var hits = Physics.RaycastAll(ray, range);
            Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
            canPlace = false;
            FurnitureInstance hitItem = null;
            foreach (var hit in hits)
            {
                if (preview != null && hit.transform.IsChildOf(preview.transform)) continue;
                hitItem = hit.collider.GetComponentInParent<FurnitureInstance>();
                if (hitItem != null) break;
                if (hit.collider.GetComponent<ApartmentFloor>() != null && hit.normal.y > .7f)
                {
                    position = transform.InverseTransformPoint(hit.point);
                    canPlace = true;
                    break;
                }
                break;
            }
            if (pointer != null)
            {
                pointer.SetPosition(0, ray.origin);
                pointer.SetPosition(1, canPlace ? transform.TransformPoint(position) : hits.Length > 0 ? hits[0].point : ray.GetPoint(range));
            }
            if (select.WasPressedThisFrame() && hitItem != null && placements.TryGetValue(hitItem.PlacementId, out var selected))
            {
                editing = selected;
                index = FindIndex(selected.catalogId);
                angle = selected.rotation.eulerAngles.y;
                scale = selected.scale.x;
                colorIndex = -1;
                DestroyPreview();
            }
            var input = stick.ReadValue<Vector2>();
            if (Mathf.Abs(input.x) > .2f) angle += input.x * turnSpeed * Time.deltaTime;
            if (Mathf.Abs(input.y) > .2f)
            {
                var limits = entries[index].scaleLimits;
                scale = Mathf.Clamp(scale + input.y * scaleSpeed * Time.deltaTime, Mathf.Max(.1f, limits.x), Mathf.Max(limits.x, limits.y));
            }
            if (preview == null)
            {
                preview = FurnitureFactory.Create(entries[index], true);
                if (colorIndex >= 0) FurnitureFactory.ApplyColor(preview, Colors[colorIndex]);
                else if (editing != null && editing.useColor) FurnitureFactory.ApplyColor(preview, editing.color);
            }
            preview.transform.SetParent(transform, false);
            preview.SetActive(canPlace);
            preview.transform.localPosition = position;
            preview.transform.localRotation = Quaternion.Euler(0, angle, 0);
            preview.transform.localScale = Vector3.one * scale;
            if (confirm.WasPressedThisFrame() && canPlace)
            {
                if (editing == null)
                {
                    var added = world.AddFurniture(entries[index].id, position, preview.transform.localRotation, Vector3.one * scale);
                    if (colorIndex >= 0) { added.useColor = true; added.color = Colors[colorIndex]; world.UpdateFurniture(added); }
                }
                else
                {
                    editing.position = position;
                    editing.rotation = preview.transform.localRotation;
                    editing.scale = Vector3.one * scale;
                    if (colorIndex >= 0) { editing.useColor = true; editing.color = Colors[colorIndex]; }
                    world.UpdateFurniture(editing);
                    ResetPreview();
                }
            }
            if (status == null) CreateStatus();
            if (status != null) status.text = (editing != null ? "Move " : "Place ") + entries[index].label + "\nTrigger place | Grip select | A next\nStick rotate/scale | Right A color | Left B save";
        }

        private Ray GetRay()
        {
            var origin = aimOrigin != null ? aimOrigin : Camera.main != null ? Camera.main.transform : transform;
            return new Ray(origin.position, origin.forward);
        }

        private int FindIndex(string id)
        {
            for (int i = 0; i < entries.Length; i++) if (entries[i].id == id) return i;
            return 0;
        }

        private void ResetPreview() { editing = null; angle = 0; scale = 1; colorIndex = -1; DestroyPreview(); }
        private void DestroyPreview() { if (preview != null) Destroy(preview); preview = null; }
        private void Rebuild()
        {
            if (shown != null) { shown.SetActive(false); Destroy(shown); }
            placements.Clear();
            shown = new GameObject("Placed Furniture");
            shown.transform.SetParent(transform, false);
            if (world.Current?.furniture == null) return;
            foreach (var item in world.Current.furniture)
            {
                if (item == null || string.IsNullOrEmpty(item.id)) continue;
                int i = FindIndex(item.catalogId);
                if (entries[i].id != item.catalogId) continue;
                var obj = FurnitureFactory.Create(entries[i], false);
                obj.transform.SetParent(shown.transform, false);
                obj.transform.localPosition = item.position;
                obj.transform.localRotation = item.rotation;
                obj.transform.localScale = item.scale;
                if (item.useColor) FurnitureFactory.ApplyColor(obj, item.color);
                obj.AddComponent<FurnitureInstance>().PlacementId = item.id;
                FurnitureUse.ApplyState(obj, item);
                placements[item.id] = item;
            }
        }

        private void CreatePointer()
        {
            var go = new GameObject("Furniture Pointer");
            go.transform.SetParent(transform, false);
            pointer = go.AddComponent<LineRenderer>();
            pointer.positionCount = 2;
            pointer.useWorldSpace = true;
            pointer.startWidth = .008f; pointer.endWidth = .004f;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                pointerMaterial = new Material(shader);
                pointerMaterial.color = new Color(.35f, .8f, 1f);
                pointer.sharedMaterial = pointerMaterial;
            }
        }
        private void CreateStatus()
        {
            if (Camera.main == null) return;
            var go = new GameObject("Furniture Status");
            go.transform.SetParent(Camera.main.transform, false);
            go.transform.localPosition = new Vector3(0, -.22f, .8f);
            status = go.AddComponent<TextMesh>();
            status.fontSize = 48; status.characterSize = .005f;
            status.anchor = TextAnchor.MiddleCenter; status.alignment = TextAlignment.Center;
            status.color = Color.white;
        }
        private void SetStatus(string message) { if (status != null) status.text = message; }
    }
}




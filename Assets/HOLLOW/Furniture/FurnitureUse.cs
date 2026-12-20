using HollowLiving.Core;
using HollowLiving.Builder;
using HollowLiving.VR;
using HollowLiving.Living;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.Furniture
{
    // Grip a supported furnishing in Explore mode to switch it on or off.
    public sealed class FurnitureUse : MonoBehaviour
    {
        private ApartmentWorld world;
        private Transform aim;
        private QuestLocomotion locomotion;
        public void SetLocomotion(QuestLocomotion value) { locomotion=value; }
        private InputAction use;
        public void SetAim(Transform value) { aim = value; }
        private void Awake()
        {
            world = GetComponent<ApartmentWorld>();
            use = new InputAction("Use furnishing", InputActionType.Button, "<XRController>{RightHand}/gripPressed");
            use.AddBinding("<Keyboard>/e");
            use.AddBinding("<HandInteraction>{RightHand}/graspFirm");
        }
        private void OnEnable() { use?.Enable(); }
        private void OnDisable() { use?.Disable(); }
        private void OnDestroy() { use?.Dispose(); }
        private void Update()
        {
            if (aim == null || world.Current == null || !use.WasPressedThisFrame()) return;
            if(locomotion!=null && locomotion.IsSeated) { locomotion.Stand(); return; }
            if (!Physics.Raycast(aim.position,aim.forward,out var hit,8)) return;
            var door=hit.collider.GetComponentInParent<DoorHinge>();
            if(door!=null) { door.Toggle(); return; }
            var instance = hit.collider.GetComponentInParent<FurnitureInstance>();
            if (instance == null || world.Current.furniture == null) return;
            var item = world.Current.furniture.Find(x => x != null && x.id == instance.PlacementId);
            if(item==null) return;
            if(item.catalogId=="sofa" || item.catalogId=="chair")
            { locomotion?.TrySit(instance.transform,item.catalogId=="sofa" ? .60f : .47f); return; }
            if(item.catalogId!="lamp" && item.catalogId!="tv" && item.catalogId!="appliance") return;
            item.active = !item.active;
            world.UpdateFurniture(item);
        }
        public static void ApplyState(GameObject root, FurniturePlacement item)
        {
            if (!item.active) return;
            if (item.catalogId == "lamp")
            {
                var light = new GameObject("Lamp light");
                light.transform.SetParent(root.transform,false);
                light.transform.localPosition = new Vector3(0,1.5f,0);
                var component = light.AddComponent<Light>();
                component.type = LightType.Point; component.range = 3; component.intensity = 1;
                component.color = new Color(1,.78f,.53f); component.shadows = LightShadows.None;
            }
            else if (item.catalogId == "tv" || item.catalogId == "appliance")
            {
                var display = GameObject.CreatePrimitive(PrimitiveType.Cube);
                display.name = "Active display"; display.transform.SetParent(root.transform,false);
                display.transform.localPosition = item.catalogId == "tv" ? new Vector3(0,.77f,-.047f) : new Vector3(0,1.55f,-.366f);
                display.transform.localScale = item.catalogId == "tv" ? new Vector3(1.12f,.60f,.012f) : new Vector3(.24f,.14f,.012f);
                var collider = display.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
                var block = new MaterialPropertyBlock();
                var color = new Color(.12f,.55f,.80f);
                block.SetColor("_BaseColor",color); block.SetColor("_Color",color);
                display.GetComponent<Renderer>().SetPropertyBlock(block);
            }
        }
    }
}
using UnityEngine;

namespace HollowLiving.Furniture
{
    public static class FurnitureFactory
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public static GameObject Create(FurnitureDefinition definition, bool preview)
        {
            var root = new GameObject(definition.label + (preview ? " Preview" : ""));
            if (definition.prefab != null)
            {
                var model = Object.Instantiate(definition.prefab, root.transform, false);
                if (preview) foreach (var c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
                return root;
            }
            Color c0 = definition.color;
            switch (definition.id)
            {
                case "sofa":
                    Box(root, new Vector3(0,.32f,0), new Vector3(2,.45f,.85f), c0, preview);
                    Box(root, new Vector3(0,.70f,.34f), new Vector3(2,.55f,.18f), c0, preview);
                    Box(root, new Vector3(-.92f,.55f,0), new Vector3(.16f,.42f,.85f), c0, preview);
                    Box(root, new Vector3(.92f,.55f,0), new Vector3(.16f,.42f,.85f), c0, preview);
                    for(int i=0;i<3;i++) Box(root,new Vector3((i-1)*.57f,.54f,-.05f),new Vector3(.55f,.13f,.61f),Color.Lerp(c0,Color.white,.12f),preview);
                    break;
                case "chair":
                    Box(root,new Vector3(0,.34f,0),new Vector3(.70f,.23f,.69f),c0,preview);
                    Box(root,new Vector3(0,.68f,.29f),new Vector3(.70f,.61f,.14f),c0,preview);
                    Box(root,new Vector3(-.34f,.51f,0),new Vector3(.11f,.31f,.68f),c0,preview);
                    Box(root,new Vector3(.34f,.51f,0),new Vector3(.11f,.31f,.68f),c0,preview);
                    foreach(float x in new[]{-.25f,.25f}) foreach(float z in new[]{-.24f,.24f})
                        Box(root,new Vector3(x,.13f,z),new Vector3(.07f,.26f,.07f),new Color(.25f,.16f,.09f),preview);
                    break;
                case "table":
                    Box(root, new Vector3(0,.75f,0), new Vector3(1.4f,.10f,.8f), c0, preview);
                    foreach (float x in new[] { -.55f, .55f }) foreach (float z in new[] { -.28f, .28f })
                        Box(root, new Vector3(x,.35f,z), new Vector3(.09f,.70f,.09f), c0, preview);
                    break;
                case "bed":
                    Box(root, new Vector3(0,.23f,0), new Vector3(1.65f,.40f,2.15f), c0, preview);
                    Box(root, new Vector3(0,.50f,0), new Vector3(1.55f,.22f,2.02f), Color.white, preview);
                    Box(root, new Vector3(0,.75f,1), new Vector3(1.65f,.9f,.15f), c0, preview);
                    break;
                case "cabinet":
                    Box(root, new Vector3(0,.85f,0), new Vector3(1.1f,1.7f,.5f), c0, preview);
                    break;
                case "lamp":
                    Box(root, new Vector3(0,.05f,0), new Vector3(.45f,.1f,.45f), c0, preview);
                    Box(root, new Vector3(0,.8f,0), new Vector3(.06f,1.5f,.06f), c0, preview);
                    Box(root, new Vector3(0,1.55f,0), new Vector3(.48f,.32f,.48f), Color.white, preview);
                    break;
                case "kitchen":
                    Box(root, new Vector3(0,.43f,0), new Vector3(1.5f,.86f,.65f), c0, preview);
                    Box(root, new Vector3(0,.89f,0), new Vector3(1.56f,.08f,.70f), Color.white, preview);
                    break;
                case "appliance":
                    Box(root, new Vector3(0,.95f,0), new Vector3(.72f,1.9f,.72f), c0, preview);
                    Box(root, new Vector3(0,1.23f,-.38f), new Vector3(.62f,.025f,.04f), Color.gray, preview);
                    break;
                case "tv":
                    Box(root, new Vector3(0,.05f,0), new Vector3(.62f,.1f,.34f), c0, preview);
                    Box(root, new Vector3(0,.28f,0), new Vector3(.10f,.4f,.10f), c0, preview);
                    Box(root, new Vector3(0,.77f,0), new Vector3(1.25f,.72f,.08f), c0, preview);
                    break;
                case "decor":
                    Box(root, new Vector3(0,.17f,0), new Vector3(.23f,.34f,.23f), c0, preview);
                    Box(root, new Vector3(0,.36f,0), new Vector3(.12f,.12f,.12f), c0, preview);
                    break;
                case "plant":
                    Box(root, new Vector3(0,.22f,0), new Vector3(.42f,.44f,.42f), new Color(.42f,.24f,.15f), preview);
                    Box(root, new Vector3(0,.85f,0), new Vector3(.65f,.85f,.65f), c0, preview);
                    break;
            }
            return root;
        }

        public static void ApplyColor(GameObject root, Color color)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColor, color);
                block.SetColor(ColorId, color);
                renderer.SetPropertyBlock(block);
                block.Clear();
            }
        }
        private static void Box(GameObject parent, Vector3 position, Vector3 size, Color color, bool preview)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var collider = part.GetComponent<Collider>();
            if (preview) collider.enabled = false;
            var renderer = part.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(block);
        }
    }
}



using System;
using UnityEngine;

namespace HollowLiving.Furniture
{
    [Serializable]
    public sealed class FurnitureDefinition
    {
        public string id;
        public string label;
        public GameObject prefab;
        public Color color = Color.white;
        public Vector2 scaleLimits = new Vector2(0.5f, 2f);
    }

    [CreateAssetMenu(menuName = "HOLLOW/Furniture Catalog")]
    public sealed class FurnitureCatalog : ScriptableObject
    {
        public FurnitureDefinition[] entries;
    }

    public static class StarterFurniture
    {
        public static FurnitureDefinition[] Create()
        {
            return new[] {
                Entry("sofa", "Sofa", new Color(.23f,.34f,.40f)),
                Entry("chair", "Lounge chair", new Color(.48f,.36f,.24f)),
                Entry("table", "Table", new Color(.48f,.29f,.14f)),
                Entry("bed", "Bed", new Color(.72f,.71f,.66f)),
                Entry("cabinet", "Cabinet", new Color(.40f,.25f,.14f)),
                Entry("lamp", "Lamp", new Color(.72f,.62f,.43f)),
                Entry("plant", "Plant", new Color(.20f,.48f,.24f)),
                Entry("kitchen", "Kitchen counter", new Color(.62f,.57f,.50f)),
                Entry("appliance", "Refrigerator", new Color(.70f,.73f,.76f)),
                Entry("tv", "Television", new Color(.10f,.13f,.16f)),
                Entry("decor", "Decor vase", new Color(.55f,.29f,.19f))
            };
        }
        private static FurnitureDefinition Entry(string id, string label, Color color) =>
            new FurnitureDefinition { id = id, label = label, color = color };
    }
}

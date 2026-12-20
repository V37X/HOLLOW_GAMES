using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowLiving.Living
{
    [Serializable]
    public sealed class ApartmentPlan
    {
        public int schemaVersion = 1;
        public string id;
        public string displayName;
        public Vector2 floorSize = new Vector2(8, 8);
        public Color floorColor = new Color(.55f,.42f,.28f);
        public Color wallColor = new Color(.85f,.82f,.76f);
        public float lightIntensity = 1f;
        public Color lightColor = Color.white;
        public int viewStyle, locationStyle, floorStyle;
        public List<WallSegment> walls = new List<WallSegment>();
        public List<FurniturePlacement> furniture = new List<FurniturePlacement>();
    }
    [Serializable]
    public sealed class WallSegment
    {
        public Vector2 start, end;
        public float height = 3, thickness = .15f;
        public List<WallOpening> openings = new List<WallOpening>();
    }
    [Serializable]
    public sealed class WallOpening
    {
        public float offset, width = 1, height = 2.2f, sill;
        public bool doorOpen;
    }
    [Serializable]
    public sealed class FurniturePlacement
    {
        public string id, catalogId;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 scale = Vector3.one;
        public bool useColor, active;
        public Color color = Color.white;
    }
    public static class StarterApartment
    {
        public static ApartmentPlan Create(string name)
        {
            var plan = new ApartmentPlan { id = Guid.NewGuid().ToString("N"), displayName = name };
            var corners = new[] { new Vector2(-4,-4), new Vector2(4,-4), new Vector2(4,4), new Vector2(-4,4) };
            for (int i = 0; i < 4; i++) plan.walls.Add(new WallSegment { start = corners[i], end = corners[(i+1)%4] });
            plan.walls[0].openings.Add(new WallOpening { offset = 3.3f, width = 1.4f, height = 2.2f });
            plan.walls[2].openings.Add(new WallOpening { offset = 2, width = 4, height = 1.3f, sill = 1 });
            Add("sofa", -1.8f, 2.8f);
            Add("table", -1.8f, 1.1f);
            Add("bed", 2.5f, 2.4f);
            Add("kitchen", 2.5f, -2.9f);
            Add("lamp", -3.4f, 2.6f);
            Add("tv", 0, -3.5f);
            Add("plant", 3.4f, .2f);
            void Add(string id, float x, float z)
            {
                plan.furniture.Add(new FurniturePlacement {
                    id = Guid.NewGuid().ToString("N"), catalogId = id,
                    position = new Vector3(x,0,z)
                });
            }
            return plan;
        }
    }
}

using System;
using UnityEngine;

namespace HollowLiving.Living
{
    public static class ApartmentTemplates
    {
        public static readonly string[] Names={"City loft","Coastal home","Mountain cabin"};
        public static ApartmentPlan Create(int style,string name)
        {
            style=Mathf.Clamp(style,0,2);
            if(style==0) return StarterApartment.Create(name);
            float x=style==1?6:4.5f, z=style==1?4.5f:5.5f;
            var plan=new ApartmentPlan {
                id=Guid.NewGuid().ToString("N"), displayName=name, locationStyle=style, floorStyle=style==1?1:0,
                floorSize=new Vector2(x*2,z*2),
                floorColor=style==1?new Color(.68f,.55f,.37f):new Color(.40f,.26f,.15f),
                wallColor=style==1?new Color(.86f,.88f,.81f):new Color(.67f,.58f,.45f),
                lightIntensity=1.05f
            };
            var corners=new[]{new Vector2(-x,-z),new Vector2(x,-z),new Vector2(x,z),new Vector2(-x,z)};
            for(int i=0;i<4;i++) plan.walls.Add(new WallSegment {start=corners[i],end=corners[(i+1)%4]});
            plan.walls[0].openings.Add(new WallOpening {offset=x-.7f,width=1.4f});
            plan.walls[2].openings.Add(new WallOpening {offset=.8f,width=x*.85f,height=1.45f,sill=.85f});
            plan.walls[2].openings.Add(new WallOpening {offset=x*1.15f,width=x*.85f,height=1.45f,sill=.85f});
            if(style==1)
            {
                plan.walls.Add(new WallSegment {start=new Vector2(2,-z),end=new Vector2(2,z),
                    openings=new System.Collections.Generic.List<WallOpening>{new WallOpening {offset=2,width=1.05f}}});
                Add("sofa",-3,2.9f); Add("table",-3,1.15f); Add("chair",-.9f,2.4f);
                Add("bed",4,2.8f); Add("kitchen",-4,-3.7f); Add("plant",.8f,3.7f); Add("lamp",-4.7f,2.7f);
            }
            else
            {
                plan.walls.Add(new WallSegment {start=new Vector2(-x,1),end=new Vector2(x,1),
                    openings=new System.Collections.Generic.List<WallOpening>{new WallOpening {offset=3.3f,width=1.05f}}});
                Add("sofa",2.9f,-.2f); Add("table",2.5f,-1.9f); Add("chair",.8f,-.2f);
                Add("bed",2.5f,3.7f); Add("kitchen",-3,-3.8f); Add("lamp",3.8f,-.6f); Add("plant",-3.5f,4.5f);
            }
            return plan;
            void Add(string id,float px,float pz)
            {
                plan.furniture.Add(new FurniturePlacement {id=Guid.NewGuid().ToString("N"),catalogId=id,
                    position=new Vector3(px,0,pz)});
            }
        }
    }
}
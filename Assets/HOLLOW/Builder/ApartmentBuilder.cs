using System.Collections.Generic;
using HollowLiving.Living;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace HollowLiving.Builder
{
    public sealed class ApartmentBuilder : MonoBehaviour
    {
        private GameObject generated;
        private readonly List<Mesh> floorMeshes=new List<Mesh>();
        public void Build(ApartmentPlan plan, Material floorMaterial, Material wallMaterial)
        {
            if (plan == null) throw new System.ArgumentNullException(nameof(plan));
            if (generated != null) { generated.SetActive(false); Destroy(generated); }
            foreach(var mesh in floorMeshes) if(mesh!=null) Destroy(mesh); floorMeshes.Clear();
            generated = new GameObject("Apartment Geometry");
            generated.transform.SetParent(transform, false);
            var floor = Box("Floor", new Vector3(0,-.1f,0), new Vector3(plan.floorSize.x,.2f,plan.floorSize.y), Quaternion.identity, floorMaterial, plan.floorStyle==2 ? plan.floorColor : Color.Lerp(plan.floorColor,Color.black,.30f));
            floor.AddComponent<ApartmentFloor>();
            floor.AddComponent<TeleportationArea>();
            if(plan.floorStyle!=2) AddFloorPattern(plan,floor.GetComponent<Renderer>().sharedMaterial);
            if (plan.walls == null) return;
            foreach (var wall in plan.walls) BuildWall(wall, wallMaterial, plan.wallColor);
        }
        private void OnDestroy()
        {
            foreach(var mesh in floorMeshes) if(mesh!=null) Destroy(mesh);
        }
        private void AddFloorPattern(ApartmentPlan plan,Material material)
        {
            bool tile=plan.floorStyle==1;
            float width=tile?.85f:.25f, length=tile?.85f:1.45f, gap=tile?.012f:.008f;
            float xmin=-plan.floorSize.x*.5f, xmax=-xmin, zmin=-plan.floorSize.y*.5f, zmax=-zmin;
            var vertices=new List<Vector3>[3]; var triangles=new List<int>[3];
            for(int i=0;i<3;i++) { vertices[i]=new List<Vector3>(); triangles[i]=new List<int>(); }
            var random=new System.Random(43);
            int row=0;
            for(float x=xmin;x<xmax-.001f;x+=width,row++)
            {
                float x0=x+gap*.5f, x1=Mathf.Min(x+width-gap*.5f,xmax);
                float offset=tile?0:(row%3)*length/3;
                for(float z=zmin-offset;z<zmax-.001f;z+=length)
                {
                    float z0=Mathf.Max(z+gap*.5f,zmin), z1=Mathf.Min(z+length-gap*.5f,zmax);
                    if(z1<=z0 || x1<=x0) continue;
                    int shade=random.Next(3), n=vertices[shade].Count;
                    vertices[shade].Add(new Vector3(x0,.002f,z0)); vertices[shade].Add(new Vector3(x0,.002f,z1));
                    vertices[shade].Add(new Vector3(x1,.002f,z1)); vertices[shade].Add(new Vector3(x1,.002f,z0));
                    triangles[shade].Add(n); triangles[shade].Add(n+1); triangles[shade].Add(n+2);
                    triangles[shade].Add(n); triangles[shade].Add(n+2); triangles[shade].Add(n+3);
                }
            }
            for(int i=0;i<3;i++)
            {
                var mesh=new Mesh(); mesh.vertices=vertices[i].ToArray(); mesh.triangles=triangles[i].ToArray();
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); floorMeshes.Add(mesh);
                var go=new GameObject("Floor finish"); go.transform.SetParent(generated.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh; var renderer=go.AddComponent<MeshRenderer>(); renderer.sharedMaterial=material;
                Color color=Color.Lerp(plan.floorColor,i==0?Color.black:Color.white,i==0?.10f:(i==1?.025f:.075f));
                var block=new MaterialPropertyBlock(); block.SetColor("_BaseColor",color); block.SetColor("_Color",color); renderer.SetPropertyBlock(block);
            }
        }
        private void BuildWall(WallSegment wall, Material material, Color color)
        {
            if (wall == null || wall.height <= 0 || wall.thickness <= 0) return;
            Vector2 delta = wall.end - wall.start;
            float length = delta.magnitude;
            if (length < .01f) return;
            Vector2 dir = delta / length;
            var rotation = Quaternion.LookRotation(new Vector3(dir.x,0,dir.y));
            var openings = new List<WallOpening>();
            if (wall.openings != null) foreach (var o in wall.openings) if (o != null) openings.Add(o);
            openings.Sort((a,b) => a.offset.CompareTo(b.offset));
            float cursor = 0;
            foreach (var o in openings)
            {
                float start = Mathf.Clamp(o.offset, cursor, length);
                float end = Mathf.Clamp(o.offset + o.width, start, length);
                if (end <= start) continue;
                Piece(cursor, start, 0, wall.height);
                float bottom = Mathf.Clamp(o.sill, 0, wall.height);
                float top = Mathf.Clamp(o.sill + o.height, bottom, wall.height);
                Piece(start, end, 0, bottom);
                Piece(start, end, top, wall.height);
                if(o.sill<=.01f && top-bottom>1.5f) AddDoor(wall,dir,rotation,o,start,end,top);
                else if(o.sill>.01f && top>bottom) AddWindowFrame(wall,dir,rotation,start,end,bottom,top);
                cursor = end;
            }
            Piece(cursor, length, 0, wall.height);
            void Piece(float a, float b, float bottom, float top)
            {
                if (b-a < .01f || top-bottom < .01f) return;
                Vector2 center = wall.start + dir * ((a+b)*.5f);
                Box("Wall", new Vector3(center.x,(bottom+top)*.5f,center.y), new Vector3(wall.thickness,top-bottom,b-a), rotation, material, color);
            }
        }
        private void AddDoor(WallSegment wall,Vector2 dir,Quaternion rotation,WallOpening opening,float start,float end,float height)
        {
            Vector2 hinge=wall.start+dir*(start+.025f);
            var pivot=new GameObject("Door hinge"); pivot.transform.SetParent(generated.transform,false);
            pivot.transform.localPosition=new Vector3(hinge.x,0,hinge.y);
            var panel=GameObject.CreatePrimitive(PrimitiveType.Cube); panel.name="Door panel";
            panel.transform.SetParent(pivot.transform,false);
            panel.transform.localPosition=new Vector3(0,height*.5f,(end-start-.05f)*.5f);
            panel.transform.localScale=new Vector3(.055f,height-.035f,end-start-.05f);
            Tint(panel,new Color(.38f,.24f,.14f));
            var handle=GameObject.CreatePrimitive(PrimitiveType.Sphere); handle.name="Door handle";
            handle.transform.SetParent(pivot.transform,false);
            handle.transform.localPosition=new Vector3(-.065f,height*.48f,(end-start)*.82f);
            handle.transform.localScale=new Vector3(.09f,.09f,.09f);
            var col=handle.GetComponent<Collider>(); col.enabled=false; Destroy(col);
            Tint(handle,new Color(.75f,.63f,.36f));
            pivot.AddComponent<DoorHinge>().Configure(opening,rotation);
        }
        private void AddWindowFrame(WallSegment wall,Vector2 dir,Quaternion rotation,float start,float end,float bottom,float top)
        {
            Color frame=new Color(.19f,.22f,.25f);
            void Bar(float along,float y,float width,float height)
            {
                Vector2 p=wall.start+dir*along;
                Box("Window frame",new Vector3(p.x,y,p.y),new Vector3(.10f,height,width),rotation,null,frame);
            }
            Bar(start+.025f,(bottom+top)*.5f,.05f,top-bottom);
            Bar(end-.025f,(bottom+top)*.5f,.05f,top-bottom);
            Bar((start+end)*.5f,bottom+.025f,end-start,.05f);
            Bar((start+end)*.5f,top-.025f,end-start,.05f);
            if(end-start>2) Bar((start+end)*.5f,(bottom+top)*.5f,.045f,top-bottom);
        }
        private static void Tint(GameObject obj,Color color)
        {
            var block=new MaterialPropertyBlock(); block.SetColor("_BaseColor",color); block.SetColor("_Color",color);
            obj.GetComponent<Renderer>().SetPropertyBlock(block);
        }
        private GameObject Box(string name, Vector3 pos, Vector3 size, Quaternion rotation, Material material, Color color)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(generated.transform, false);
            box.transform.localPosition = pos; box.transform.localRotation = rotation; box.transform.localScale = size;
            var renderer = box.GetComponent<Renderer>();
            if (material != null) renderer.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color); block.SetColor("_Color", color); renderer.SetPropertyBlock(block);
            return box;
        }
    }
}

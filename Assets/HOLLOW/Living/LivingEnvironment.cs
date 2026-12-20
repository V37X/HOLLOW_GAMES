using System;
using System.Collections;
using System.Collections.Generic;
using HollowLiving.Core;
using HollowLiving.Diagnostics;
using UnityEngine;

namespace HollowLiving.Living
{
    public sealed class LivingEnvironment : MonoBehaviour
    {
        private ApartmentWorld world;
        private Camera eye;
        private Light sun;
        private GameObject view;
        private readonly List<Mesh> meshes=new List<Mesh>();
        private int lastLocation=-1,lastTime=-1;
        private IEnumerator Start()
        {
            yield return null;
            BootDebugOverlay.MarkStage("Preparing apartment environment");
            try
            {
                world=GetComponent<ApartmentWorld>(); world.PlanChanged+=Refresh;
                eye=Camera.main;
                foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(light.type==LightType.Directional) { sun=light; break; }
                Refresh();
            }
            catch (Exception e) { Debug.LogException(e, this); }
        }
        private void OnDestroy()
        {
            if(world!=null) world.PlanChanged-=Refresh;
            ClearView();
        }
        private void ClearView()
        {
            if(view!=null) { view.SetActive(false); Destroy(view); view=null; }
            foreach(var mesh in meshes) if(mesh!=null) Destroy(mesh);
            meshes.Clear();
        }
        private void Refresh()
        {
            if(world==null || world.Current==null) return;
            int location=Mathf.Clamp(world.Current.locationStyle,0,2), time=Mathf.Clamp(world.Current.viewStyle,0,2);
            Color sky=time==1 ? new Color(.80f,.48f,.30f) : time==2 ? new Color(.045f,.065f,.15f) : new Color(.42f,.67f,.88f);
            if(eye!=null) { eye.clearFlags=CameraClearFlags.SolidColor; eye.backgroundColor=sky; }
            RenderSettings.ambientLight=Color.Lerp(sky,Color.white,time==2?.16f:.44f);
            if(sun!=null)
            {
                sun.intensity=world.Current.lightIntensity*(time==2?.28f:time==1?.76f:1);
                sun.color=world.Current.lightColor*(time==1?new Color(1,.76f,.56f):time==2?new Color(.54f,.64f,1):Color.white);
                sun.transform.rotation=Quaternion.Euler(time==1?18:time==2?35:48,-30,0);
            }
            if(location==lastLocation && time==lastTime && view!=null) return;
            lastLocation=location; lastTime=time; ClearView();
            view=new GameObject("Exterior view"); view.transform.SetParent(transform,false);
            var random=new System.Random(27);
            if(location==0) City(random,time);
            else if(location==1) Coast(random,time);
            else Mountains(random,time);
            Color disk=time==2?new Color(.88f,.90f,.78f):new Color(1,.79f,.43f);
            Shape(PrimitiveType.Sphere,new Vector3(time==1?-14:18,15,72),new Vector3(5,5,5),disk);
        }
        private void City(System.Random random,int time)
        {
            var windows=new List<Vector3>(); var tris=new List<int>();
            for(int row=0;row<2;row++) for(int i=0;i<16;i++)
            {
                float x=-40+i*5.5f+(float)random.NextDouble()*1.3f, z=22+row*13+(float)random.NextDouble()*3;
                float h=5+(float)random.NextDouble()*(row==0?14:22), width=3+(float)random.NextDouble()*1.2f;
                Color c=Color.Lerp(new Color(.23f,.30f,.37f),new Color(.59f,.63f,.65f),(float)random.NextDouble());
                Shape(PrimitiveType.Cube,new Vector3(x,h*.5f-4,z),new Vector3(width,h,3),c);
                for(float y=-2.6f;y<h-4.6f;y+=.95f) for(float wx=-width*.5f+.38f;wx<width*.5f-.18f;wx+=.70f)
                {
                    if(random.NextDouble()<.22) continue;
                    float px=x+wx,pz=z-1.51f; int n=windows.Count;
                    windows.Add(new Vector3(px-.19f,y-.25f,pz)); windows.Add(new Vector3(px-.19f,y+.25f,pz));
                    windows.Add(new Vector3(px+.19f,y+.25f,pz)); windows.Add(new Vector3(px+.19f,y-.25f,pz));
                    tris.Add(n); tris.Add(n+1); tris.Add(n+2); tris.Add(n); tris.Add(n+2); tris.Add(n+3);
                }
            }
            var mesh=new Mesh(); mesh.vertices=windows.ToArray(); mesh.triangles=tris.ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
            var go=new GameObject("City windows"); go.transform.SetParent(view.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            var sample=GameObject.CreatePrimitive(PrimitiveType.Cube); sample.SetActive(false);
            renderer.sharedMaterial=sample.GetComponent<Renderer>().sharedMaterial; Destroy(sample);
            Tint(renderer,time==2?new Color(.95f,.72f,.34f):new Color(.24f,.43f,.53f));
        }
        private void Coast(System.Random random,int time)
        {
            Shape(PrimitiveType.Cube,new Vector3(0,-2.8f,43),new Vector3(120,.1f,78),
                time==2?new Color(.06f,.18f,.26f):new Color(.12f,.48f,.59f));
            Shape(PrimitiveType.Cube,new Vector3(0,-2.65f,8),new Vector3(90,.12f,8),new Color(.76f,.66f,.43f));
            for(int i=0;i<9;i++)
            {
                float x=-39+i*10, z=36+(float)random.NextDouble()*13;
                Shape(PrimitiveType.Sphere,new Vector3(x,-2.7f,z),new Vector3(9,2+(float)random.NextDouble()*5,8),
                    new Color(.20f,.36f,.28f));
            }
            for(int i=0;i<9;i++)
                Shape(PrimitiveType.Cube,new Vector3(-24+i*6,-2.69f,18+(float)random.NextDouble()*12),
                    new Vector3(1.8f,.015f,.08f),new Color(.60f,.79f,.80f));
        }
        private void Mountains(System.Random random,int time)
        {
            Shape(PrimitiveType.Cube,new Vector3(0,-3.1f,42),new Vector3(120,.12f,80),new Color(.25f,.34f,.22f));
            for(int row=0;row<2;row++) for(int i=0;i<10;i++)
                Mountain(new Vector3(-44+i*10,-3,26+row*18+(float)random.NextDouble()*4),
                    7+(float)random.NextDouble()*6,6+row*5+(float)random.NextDouble()*8,random,row);
        }
        private void Mountain(Vector3 center,float radius,float height,System.Random random,int row)
        {
            const int sides=9, rings=5;
            var v=new Vector3[sides*rings]; var t=new List<int>();
            for(int j=0;j<rings;j++) for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides, f=1-j/(float)rings;
                float r=radius*f*(.82f+(float)random.NextDouble()*.32f);
                v[j*sides+i]=center+new Vector3(Mathf.Cos(a)*r,
                    height*(1-f)+(float)random.NextDouble()*height*.08f,Mathf.Sin(a)*r);
            }
            for(int j=0;j<rings-1;j++) for(int i=0;i<sides;i++)
            {
                int a=j*sides+i,b=(j+1)*sides+i,c=(j+1)*sides+(i+1)%sides,d=j*sides+(i+1)%sides;
                t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d);
            }
            int peak=v.Length-1;
            for(int i=1;i<sides-1;i++) { t.Add(peak-sides+1); t.Add(peak-sides+1+i+1); t.Add(peak-sides+1+i); }
            var mesh=new Mesh(); mesh.vertices=v; mesh.triangles=t.ToArray(); mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
            var go=new GameObject("Mountain ridge"); go.transform.SetParent(view.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh; var renderer=go.AddComponent<MeshRenderer>();
            var sample=GameObject.CreatePrimitive(PrimitiveType.Cube); sample.SetActive(false);
            renderer.sharedMaterial=sample.GetComponent<Renderer>().sharedMaterial; Destroy(sample);
            Tint(renderer,row==0?new Color(.25f,.38f,.29f):new Color(.43f,.51f,.48f));
        }
        private void Shape(PrimitiveType type,Vector3 pos,Vector3 size,Color color)
        {
            var go=GameObject.CreatePrimitive(type); go.transform.SetParent(view.transform,false);
            go.transform.localPosition=pos; go.transform.localScale=size;
            var col=go.GetComponent<Collider>(); col.enabled=false; Destroy(col);
            Tint(go.GetComponent<Renderer>(),color);
        }
        private static void Tint(Renderer renderer,Color color)
        {
            var block=new MaterialPropertyBlock(); block.SetColor("_BaseColor",color); block.SetColor("_Color",color);
            renderer.SetPropertyBlock(block);
        }
    }
}
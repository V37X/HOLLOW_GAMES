using System.Collections.Generic;
using UnityEngine;

namespace HollowLiving.Avatar
{
    // Procedural, articulated model. A rigged model can replace this component later.
    public sealed partial class CompanionAvatar : MonoBehaviour
    {
        private Transform head, mouth, leftEye, rightEye, leftArm, rightArm, leftElbow, rightElbow;
        private Transform leftLeg, rightLeg, leftKnee, rightKnee;
        private GameObject model;
        private Material surface;
        private Mesh sphere;
        private readonly List<Mesh> meshes=new List<Mesh>();
        private float phase, mouthHeight;
        public float Height { get; private set; } = 1.8f;

        private struct Ring
        {
            public float y,x,z,center;
            public Ring(float y,float x,float z,float center=0) { this.y=y; this.x=x; this.z=z; this.center=center; }
        }
        private static Ring R(float y,float x,float z,float center=0) => new Ring(y,x,z,center);
        private static float L(float a,float b,float t) => Mathf.Lerp(a,b,Mathf.Clamp01(t));

        public void Configure(AvatarAppearance appearance)
        {
            appearance.EnsureProfiles();
            var b=appearance.Body; var w=appearance.Clothes;
            if(model!=null) { model.SetActive(false); Destroy(model); }
            foreach(var mesh in meshes) if(mesh!=null) Destroy(mesh);
            meshes.Clear();
            if(surface==null)
            {
                var sample=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sample.SetActive(false); surface=sample.GetComponent<Renderer>().sharedMaterial;
                sphere=sample.GetComponent<MeshFilter>().sharedMesh; Destroy(sample);
            }
            model=new GameObject("Procedural Companion"); model.transform.SetParent(transform,false);
            float scale=L(.88f,1.12f,b.stature);
            model.transform.localScale=Vector3.one*scale;
            float thigh=L(.37f,.49f,b.thighLength), shin=L(.34f,.46f,b.shinLength), ankle=.085f;
            float hipY=thigh+shin+ankle, torso=L(.47f,.63f,b.torsoLength);
            float shoulderY=hipY+torso, neck=L(.075f,.14f,b.neckLength);
            float shoulder=L(.175f,.255f,b.shoulders), chest=L(.14f,.205f,b.torsoWidth);
            float depth=L(.095f,.15f,b.torsoDepth), waist=L(.105f,.165f,b.waist), hip=L(.145f,.215f,b.hips);
            float neckR=L(.048f,.075f,b.neckWidth), hipDepth=depth*L(.88f,1.18f,b.hipDepth), slope=L(.0f,.035f,b.shoulderSlope);
            Color skin=AvatarPalette.Skin[AvatarPalette.Index(appearance.skinColor,AvatarPalette.Skin.Length)];
            Color hair=AvatarPalette.Hair[AvatarPalette.Index(appearance.hairColor,AvatarPalette.Hair.Length)];
            Color eyes=AvatarPalette.Eyes[AvatarPalette.Index(appearance.eyeColor,AvatarPalette.Eyes.Length)];
            Color top=AvatarPalette.FabricAt(w.topColor), bottom=AvatarPalette.FabricAt(w.bottomColor);
            Color outer=AvatarPalette.FabricAt(w.outerColor), shoes=AvatarPalette.FabricAt(w.shoeColor);
            Color accent=AvatarPalette.FabricAt(w.accessoryColor), hatColor=AvatarPalette.FabricAt(w.headwearColor);
            int topStyle=AvatarPalette.Index(w.top,AvatarWardrobe.Tops.Length);
            int bottomStyle=AvatarPalette.Index(w.bottom,AvatarWardrobe.Bottoms.Length);
            int layer=AvatarPalette.Index(w.outer,AvatarWardrobe.Layers.Length);
            int shoeStyle=AvatarPalette.Index(w.shoes,AvatarWardrobe.Shoes.Length);

            // The clothing surface follows the body proportions.
            float hem=hipY+(topStyle==7 ? -.19f : -.035f);
            Loft(model.transform,top,
                R(hem,hip*1.02f,hipDepth*.91f), R(hipY+.07f,waist*1.04f,depth*.88f),
                R(hipY+torso*.60f,chest,depth), R(shoulderY-.025f-slope,shoulder,depth*.80f),
                R(shoulderY+.025f,neckR*1.25f,neckR*1.15f));
            Loft(model.transform,skin,R(shoulderY,neckR,neckR),R(shoulderY+neck,neckR*.86f,neckR*.86f));
            if(topStyle==1 || topStyle==2 || topStyle==4 || topStyle==8 || topStyle==9 || topStyle==10)
            {
                Loft(model.transform,top,R(shoulderY-.025f,neckR*1.55f,neckR*1.48f),
                    R(shoulderY+.04f,neckR*1.12f,neckR*1.12f));
                if(topStyle==2 || topStyle==8 || topStyle==10) for(int i=0;i<4;i++)
                    Ball(model.transform,new Vector3(0,shoulderY-.07f-i*.075f,depth*.94f),
                        new Vector3(.012f,.012f,.012f),AvatarPalette.FabricAt(w.topColor==10?0:10));
                if(topStyle==4) Ball(model.transform,new Vector3(0,shoulderY-.02f,-depth*.83f),
                    new Vector3(neckR*3.5f,.19f,.13f),top);
            }
            if(topStyle==9) Loft(model.transform,top,R(shoulderY,neckR*1.22f,neckR*1.20f),R(shoulderY+neck*.67f,neckR*1.08f,neckR*1.08f));
            if(topStyle==3 || topStyle==4) Loft(model.transform,top,R(hipY-.035f,hip*1.035f,depth*.93f),R(hipY+.015f,hip*1.02f,depth*.93f));
            if(topStyle==4)
                foreach(float side in new[]{-1f,1f}) Ball(model.transform,new Vector3(side*neckR*.62f,shoulderY-.065f,depth*.92f),new Vector3(.009f,.13f,.009f),top);
            if(layer!=0)
            {
                float end=hipY-(layer==5 ? .36f : layer==3 ? .29f : layer==4 ? .10f : .055f);
                OpenLoft(model.transform,outer,R(end,hip*1.10f,depth*1.10f),
                    R(hipY+torso*.20f,waist*1.12f,depth*1.08f),
                    R(shoulderY-.025f,shoulder*1.05f,depth*1.10f),
                    R(shoulderY+.025f,neckR*1.55f,neckR*1.45f));
                if(layer==1 || layer==2 || layer==4 || layer==6)
                    foreach(float side in new[]{-1f,1f}) Ball(model.transform,new Vector3(side*chest*.72f,shoulderY-.18f,depth*.80f),new Vector3(.040f,.17f,.024f),outer);
                if(layer==6) foreach(float side in new[]{-1f,1f}) Ball(model.transform,new Vector3(side*chest*.56f,shoulderY-.13f,depth*.94f),new Vector3(.065f,.065f,.021f),outer);
                if(layer==2 || layer==4)
                    for(int i=0;i<3;i++) Ball(model.transform,new Vector3(0,shoulderY-.13f-i*.11f,depth*1.10f),
                        new Vector3(.015f,.015f,.015f),accent);
            }
            if(bottomStyle==5 || bottomStyle==6 || bottomStyle==8)
            {
                float hemY=bottomStyle==6 ? ankle+shin*.65f : hipY-thigh*.62f;
                SkirtSurface(model.transform,bottom,bottomStyle==8,R(hemY,hip*1.43f,depth*1.48f),
                    R(hipY-.06f,hip*1.10f,hipDepth*1.10f),R(hipY+.045f,waist*1.02f,depth*.91f));
            }
            else Loft(model.transform,bottom,R(hipY-.10f,hip*.94f,hipDepth*.90f),
                R(hipY+.015f,hip,hipDepth),R(hipY+.065f,waist*1.03f,depth*.90f));

            Loft(model.transform,bottom,R(hipY+.025f,waist*1.045f,depth*.94f),R(hipY+.065f,waist*1.045f,depth*.94f));
            head=Joint(model.transform,new Vector3(0,shoulderY+neck*.88f,0));
            float hw=L(.092f,.132f,b.headWidth), hh=L(.245f,.315f,b.headHeight), hd=.105f;
            float jaw=L(.61f,.91f,b.jaw), cheek=L(.89f,1.08f,b.cheeks), chin=L(.38f,.64f,b.chinWidth);
            Loft(head,skin,R(0,hw*chin,hd*.50f),R(hh*L(.12f,.20f,b.chinLength),hw*jaw,hd*.76f),
                R(hh*.43f,hw*cheek,hd),R(hh*L(.67f,.77f,b.forehead),hw,hd*.98f),
                R(hh*.92f,hw*.76f,hd*.73f),R(hh,hw*.12f,hd*.14f));
            float ear=L(.72f,1.30f,b.earSize);
            foreach(float side in new[]{-1f,1f})
                Ball(head,new Vector3(side*hw,hh*.44f,0),new Vector3(.034f*ear,.068f*ear,.032f*ear),skin);
            float eyeY=hh*L(.46f,.65f,b.eyeHeight), spacing=hw*L(.36f,.55f,b.eyeSpacing);
            float eyeW=L(.032f,.049f,b.eyeSize), eyeH=eyeW*.57f;
            leftEye=Eye(head,new Vector3(-spacing,eyeY,hd*.87f),eyeW,eyeH,eyes);
            rightEye=Eye(head,new Vector3(spacing,eyeY,hd*.87f),eyeW,eyeH,eyes);
            float tilt=L(-8,8,b.eyeTilt); leftEye.localRotation=Quaternion.Euler(0,0,-tilt); rightEye.localRotation=Quaternion.Euler(0,0,tilt);
            float brow=L(.007f,.017f,b.brows);
            leftBrow=Ball(head,new Vector3(-spacing,eyeY+eyeH*.95f,hd*.87f),
                new Vector3(eyeW*1.12f,brow,.015f),hair);
            rightBrow=Ball(head,new Vector3(spacing,eyeY+eyeH*.95f,hd*.87f),
                new Vector3(eyeW*1.12f,brow,.015f),hair);
            Ball(head,new Vector3(0,hh*.40f,hd*.99f),new Vector3(
                L(.023f,.043f,b.noseWidth),L(.045f,.070f,b.noseLength),L(.025f,.047f,b.noseLength)),skin);
            Ball(head,new Vector3(0,hh*.51f,hd*.98f),new Vector3(L(.012f,.025f,b.noseBridge),hh*.20f,.018f),skin);
            float mw=L(.039f,.071f,b.mouth); mouthHeight=L(.008f,.019f,b.lipFullness);
            mouth=Ball(head,new Vector3(0,hh*.22f,hd*.83f),new Vector3(mw,mouthHeight,.018f),new Color(.43f,.22f,.18f));

            int style=AvatarPalette.Index(appearance.HairStyle,AvatarWardrobe.Hairstyles.Length);
            Ball(head,new Vector3(0,hh*.78f,-.018f),new Vector3(hw*2.10f,hh*(style==2 ? .40f : .57f),hd*2.02f),hair);
            if(style==1 || style==3 || style==4)
            {
                float length=style==1 ? hh*1.25f : hh*.69f;
                Ball(head,new Vector3(0,hh*.43f,-hd*.72f),new Vector3(hw*1.86f,length,hd*.91f),hair);
                if(style==4) Ball(head,new Vector3(0,hh*.35f,-hd*1.42f),new Vector3(hw*.82f,hh*.98f,hd*.81f),hair);
            }
            if(style==5)
                for(int i=0;i<9;i++)
                {
                    float angle=i*Mathf.PI*2/9;
                    Ball(head,new Vector3(Mathf.Cos(angle)*hw*.70f,hh*.88f,Mathf.Sin(angle)*hd*.70f-.015f),
                        new Vector3(hw*.85f,hh*.34f,hd*.85f),hair);
                }
            int hat=AvatarPalette.Index(w.headwear,AvatarWardrobe.Headwear.Length);
            if(hat!=0 && hat!=5)
            {
                Ball(head,new Vector3(0,hh*.91f,-.01f),new Vector3(hw*(hat==4?2.60f:2.24f),hh*(hat==4?.32f:.48f),hd*2.20f),hatColor);
                if(hat==1 || hat==3 || hat==5)
                    Ball(head,new Vector3(0,hh*.83f,hat==1 || hat==5 ? hd*.80f : 0),
                        new Vector3(hw*(hat==3?3.0f:1.72f),.022f,hd*(hat==3?3.0f:1.7f)),hatColor);
            }
            if(hat==5) Ball(head,new Vector3(0,hh*.78f,hd*.83f),new Vector3(hw*1.90f,.022f,hd*1.20f),hatColor);
            int accessory=AvatarPalette.Index(w.accessory,AvatarWardrobe.Accessories.Length);
            if(accessory==1)
                foreach(float side in new[]{-1f,1f})
                    Frame(head,new Vector3(side*spacing,eyeY,hd*1.07f),eyeW*.68f,eyeH*.86f,accent);
            if(accessory==1) Ball(head,new Vector3(0,eyeY,hd*1.07f),new Vector3(spacing*.65f,.006f,.006f),accent);
            if(accessory==5) Loft(model.transform,accent,R(shoulderY-.04f,neckR*1.55f,neckR*1.55f),R(shoulderY+.01f,neckR*1.40f,neckR*1.40f));
            if(accessory==6) foreach(float side in new[]{-1f,1f}) Ball(head,new Vector3(side*hw*1.07f,hh*.45f,0),new Vector3(.046f,.083f,.069f),accent);
            if(accessory==2)
                Loft(model.transform,accent,R(shoulderY-.03f,neckR*1.8f,neckR*1.65f),
                    R(shoulderY+neck*.50f,neckR*1.50f,neckR*1.50f));
            if(accessory==4)
                Ball(model.transform,new Vector3(hip*.98f,hipY+.09f,0),new Vector3(.14f,.23f,.19f),accent);

            float upper=L(.235f,.305f,b.upperArmLength), fore=L(.205f,.265f,b.forearmLength);
            float armR=L(.045f,.072f,b.upperArmWidth), foreR=L(.038f,.060f,b.forearmWidth);
            leftArm=Joint(model.transform,new Vector3(-shoulder,shoulderY-.035f-slope,0));
            rightArm=Joint(model.transform,new Vector3(shoulder,shoulderY-.035f-slope,0));
            leftElbow=Arm(leftArm,upper,fore,armR,foreR,b,skin,top,outer,topStyle,layer,accessory,accent,-1,out leftWrist,out leftFingers);
            rightElbow=Arm(rightArm,upper,fore,armR,foreR,b,skin,top,outer,topStyle,layer,accessory==7?7:0,accent,1,out rightWrist,out rightFingers);
            leftLeg=Joint(model.transform,new Vector3(-hip*.49f,hipY,0));
            rightLeg=Joint(model.transform,new Vector3(hip*.49f,hipY,0));
            leftKnee=Leg(leftLeg,thigh,shin,ankle,b,skin,bottom,shoes,bottomStyle,shoeStyle,-1,out leftAnkle);
            rightKnee=Leg(rightLeg,thigh,shin,ankle,b,skin,bottom,shoes,bottomStyle,shoeStyle,1,out rightAnkle);
            Height=(shoulderY+neck+hh)*scale;
            ResetMotionRig(hipY,shoulderY,upper,fore);
        }

        private Transform Arm(Transform joint,float upper,float fore,float r,float f,BodyShape b,Color skin,
            Color top,Color outer,int style,int layerStyle,int accessory,Color accent,float side,out Transform wristJoint,out Transform[] fingerJoints)
        {
            bool longSleeve=layerStyle!=0 || style==2 || style==3 || style==4 || style==5 || style==9 || style==10;
            Color sleeve=layerStyle!=0 ? outer : top;
            Loft(joint,longSleeve?sleeve:skin,R(-upper,r*.69f,r*.69f),R(-upper*.45f,r,r),R(0,r*.90f,r*.90f));
            if(!longSleeve && style!=6 && style!=9)
                Loft(joint,top,R(-upper*.52f,r*1.12f,r*1.12f),R(0,r*1.09f,r*1.09f));
            var elbow=Joint(joint,new Vector3(0,-upper,0));
            float wrist=L(.025f,.044f,b.wristWidth);
            Loft(elbow,longSleeve?sleeve:skin,R(-fore,wrist,wrist),R(-fore*.38f,f,f),R(0,r*.71f,r*.71f));
            float hand=L(.78f,1.22f,b.hands);
            float palm=L(.066f,.096f,b.palmWidth)*hand, fingers=L(.044f,.080f,b.fingerLength)*hand;
            Color handColor=accessory==7 ? accent : skin;
            wristJoint=Joint(elbow,new Vector3(0,-fore,0));
            Ball(wristJoint,new Vector3(0,-.038f*hand,0),new Vector3(palm,.082f*hand,.044f*hand),handColor);
            fingerJoints=new Transform[4];
            for(int i=0;i<4;i++)
            {
                float length=fingers*(i==0 || i==3 ? .83f : 1f);
                fingerJoints[i]=Joint(wristJoint,new Vector3((i-1.5f)*palm*.22f,-.074f*hand,0));
                Ball(fingerJoints[i],new Vector3(0,-length*.43f,0),new Vector3(palm*.24f,length,.024f*hand),handColor);
            }
            Ball(wristJoint,new Vector3(-side*palm*.48f,-.047f*hand,.009f),new Vector3(palm*.33f,.063f*hand,.028f*hand),handColor);
            if(accessory==3) Loft(elbow,accent,R(-fore+.025f,f*.82f,f*.82f),R(-fore+.05f,f*.87f,f*.87f));
            return elbow;
        }
        private Transform Leg(Transform joint,float thigh,float shin,float ankle,BodyShape b,Color skin,
            Color bottom,Color shoe,int style,int shoeStyle,float side,out Transform ankleJoint)
        {
            float cut=style==3 ? 1.06f : style==1 ? .97f : 1f;
            float t=L(.069f,.105f,b.thighWidth)*cut, calf=L(.044f,.074f,b.calfWidth), a=L(.032f,.049f,b.ankleWidth);
            float kneeWidth=L(.040f,.069f,b.kneeWidth);
            bool skirt=style==5 || style==6 || style==8, shorts=style==4;
            Loft(joint,skirt?skin:bottom,R(-thigh,kneeWidth,kneeWidth),R(-thigh*.42f,t,t*1.04f),R(0,t*.91f,t*.94f));
            if(style==7) Ball(joint,new Vector3(side*t*.86f,-thigh*.42f,0),new Vector3(.040f,thigh*.38f,t*1.30f),bottom);
            var knee=Joint(joint,new Vector3(0,-thigh,0));
            Loft(knee,skirt || shorts ? skin : bottom,R(-shin,a*(style==9?1.65f:1),a*(style==9?1.65f:1)),R(-shin*.39f,calf,calf),
                R(0,kneeWidth,kneeWidth));
            ankleJoint=Joint(knee,new Vector3(0,-shin,0));
            float foot=L(.21f,.30f,b.footLength), width=L(.080f,.118f,b.footWidth);
            Ball(ankleJoint,new Vector3(0,-ankle*.36f,foot*.17f),
                new Vector3(width,ankle*L(1.18f,1.68f,b.footHeight),foot),shoeStyle==4?skin:shoe);
            Color sole=Color.Lerp(shoe,new Color(.08f,.08f,.09f),.55f);
            Ball(ankleJoint,new Vector3(0,-ankle*.78f,foot*.17f),
                new Vector3(width*1.05f,.025f,foot*1.04f),sole);
            if(shoeStyle==0 || shoeStyle==5 || shoeStyle==6)
                for(int i=0;i<3;i++)
                    Ball(ankleJoint,new Vector3(0,-ankle*.02f,foot*(.10f+i*.10f)),
                        new Vector3(width*.60f,.009f,.011f),Color.Lerp(shoe,Color.white,.6f));
            if(shoeStyle==2 || shoeStyle==4 || shoeStyle==7)
                Ball(ankleJoint,new Vector3(0,-ankle*.12f,foot*.20f),
                    new Vector3(width*.91f,.023f,foot*.19f),shoe);
            if(style==3) Loft(knee,bottom,R(-shin,a*1.12f,a*1.12f),R(-shin+.045f,a*1.18f,a*1.18f));
            if(shoeStyle==1 || shoeStyle==5 || shoeStyle==6)
                Loft(knee,shoe,R(-shin,a*1.28f,a*1.28f),R(-shin*.72f,calf*1.10f,calf*1.10f));

            return knee;
        }
        private Transform Eye(Transform parent,Vector3 pos,float width,float height,Color iris)
        {
            var pivot=Joint(parent,pos);
            Ball(pivot,Vector3.zero,new Vector3(width,height,.018f),new Color(.88f,.87f,.80f));
            Ball(pivot,new Vector3(0,0,.009f),new Vector3(width*.46f,height*.91f,.012f),iris);
            Ball(pivot,new Vector3(0,0,.015f),new Vector3(width*.21f,height*.65f,.008f),new Color(.06f,.05f,.04f));
            return pivot;
        }
        private void Frame(Transform parent,Vector3 center,float rx,float ry,Color color)
        {
            const int segments=20, sides=6;
            var vertices=new Vector3[segments*sides]; var triangles=new int[segments*sides*6];
            for(int i=0;i<segments;i++) for(int j=0;j<sides;j++)
            {
                float u=i*Mathf.PI*2/segments, v=j*Mathf.PI*2/sides, tube=.0025f;
                vertices[i*sides+j]=center+new Vector3(
                    Mathf.Cos(u)*(rx+tube*Mathf.Cos(v)),Mathf.Sin(u)*(ry+tube*Mathf.Cos(v)),tube*Mathf.Sin(v));
            }
            int k=0;
            for(int i=0;i<segments;i++) for(int j=0;j<sides;j++)
            {
                int a=i*sides+j,b=((i+1)%segments)*sides+j,c=((i+1)%segments)*sides+(j+1)%sides,d=i*sides+(j+1)%sides;
                triangles[k++]=a; triangles[k++]=b; triangles[k++]=c; triangles[k++]=a; triangles[k++]=c; triangles[k++]=d;
            }
            var mesh=new Mesh(); mesh.vertices=vertices; mesh.triangles=triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
            var go=new GameObject("Glasses frame"); go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh; Colorize(go.AddComponent<MeshRenderer>(),color);
        }
        private static Transform Joint(Transform parent,Vector3 pos)
        {
            var go=new GameObject("Joint"); go.transform.SetParent(parent,false); go.transform.localPosition=pos; return go.transform;
        }
        private void Colorize(Renderer renderer,Color color)
        {
            renderer.sharedMaterial=surface;
            var block=new MaterialPropertyBlock(); block.SetColor("_BaseColor",color); block.SetColor("_Color",color);
            renderer.SetPropertyBlock(block);
        }
        private Transform Ball(Transform parent,Vector3 pos,Vector3 size,Color color)
        {
            var go=new GameObject("Detail"); go.transform.SetParent(parent,false);
            go.transform.localPosition=pos; go.transform.localScale=size;
            go.AddComponent<MeshFilter>().sharedMesh=sphere;
            Colorize(go.AddComponent<MeshRenderer>(),color); return go.transform;
        }
        private void Loft(Transform parent,Color color,params Ring[] rings)
        {
            Surface(parent,color,false,rings);
        }
        private void OpenLoft(Transform parent,Color color,params Ring[] rings) => Surface(parent,color,true,rings);
        private void SkirtSurface(Transform parent,Color color,bool pleated,params Ring[] rings) => Surface(parent,color,false,rings,pleated);
        private void Surface(Transform parent,Color color,bool openFront,Ring[] rings,bool pleated=false)
        {
            const int n=16;
            var vertices=new Vector3[rings.Length*n]; var triangles=new int[(rings.Length-1)*(n-(openFront?2:0))*6];
            for(int j=0;j<rings.Length;j++) for(int i=0;i<n;i++)
            {
                float angle=i*Mathf.PI*2/n; var r=rings[j];
                float fold=pleated && i%2==0 ? 1.045f : 1f;
                vertices[j*n+i]=new Vector3(Mathf.Cos(angle)*r.x*fold,r.y,Mathf.Sin(angle)*r.z*fold+r.center);
            }
            int k=0;
            for(int j=0;j<rings.Length-1;j++) for(int i=0;i<n;i++)
            {
                if(openFront && (i==3 || i==4)) continue;
                int a=j*n+i, d=j*n+(i+1)%n, b=(j+1)*n+i, c=(j+1)*n+(i+1)%n;
                triangles[k++]=a; triangles[k++]=b; triangles[k++]=c;
                triangles[k++]=a; triangles[k++]=c; triangles[k++]=d;
            }
            var mesh=new Mesh(); mesh.name="Body surface"; mesh.vertices=vertices; mesh.triangles=triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
            var go=new GameObject("Fitted surface"); go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh; Colorize(go.AddComponent<MeshRenderer>(),color);
        }
        private void OnDestroy() { foreach(var mesh in meshes) if(mesh!=null) Destroy(mesh); }
    }
}

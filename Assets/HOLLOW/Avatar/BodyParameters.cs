using System;

namespace HollowLiving.Avatar
{
    public sealed class BodyParameter
    {
        public readonly string Name;
        public readonly Func<BodyShape,float> Read;
        public readonly Action<BodyShape,float> Write;
        public BodyParameter(string name,Func<BodyShape,float> read,Action<BodyShape,float> write)
        { Name=name; Read=read; Write=write; }
    }
    public static class BodyParameters
    {
        private static BodyParameter P(string n,Func<BodyShape,float> r,Action<BodyShape,float> w) => new BodyParameter(n,r,w);
        public static readonly string[] Groups={"Head and face","Torso and neck","Arms and hands","Legs and feet"};
        public static readonly BodyParameter[][] All={
            new[] {
                P("Head width",b=>b.headWidth,(b,v)=>b.headWidth=v), P("Head height",b=>b.headHeight,(b,v)=>b.headHeight=v),
                P("Jaw width",b=>b.jaw,(b,v)=>b.jaw=v), P("Cheek width",b=>b.cheeks,(b,v)=>b.cheeks=v),
                P("Nose width",b=>b.noseWidth,(b,v)=>b.noseWidth=v), P("Nose length",b=>b.noseLength,(b,v)=>b.noseLength=v),
                P("Ear size",b=>b.earSize,(b,v)=>b.earSize=v), P("Eye size",b=>b.eyeSize,(b,v)=>b.eyeSize=v),
                P("Eye spacing",b=>b.eyeSpacing,(b,v)=>b.eyeSpacing=v), P("Eye height",b=>b.eyeHeight,(b,v)=>b.eyeHeight=v),
                P("Brow thickness",b=>b.brows,(b,v)=>b.brows=v), P("Mouth width",b=>b.mouth,(b,v)=>b.mouth=v),
                P("Chin width",b=>b.chinWidth,(b,v)=>b.chinWidth=v), P("Chin length",b=>b.chinLength,(b,v)=>b.chinLength=v),
                P("Forehead height",b=>b.forehead,(b,v)=>b.forehead=v), P("Eye angle",b=>b.eyeTilt,(b,v)=>b.eyeTilt=v),
                P("Lip thickness",b=>b.lipFullness,(b,v)=>b.lipFullness=v), P("Nose bridge",b=>b.noseBridge,(b,v)=>b.noseBridge=v)
            },
            new[] {
                P("Overall height",b=>b.stature,(b,v)=>b.stature=v), P("Neck length",b=>b.neckLength,(b,v)=>b.neckLength=v),
                P("Neck width",b=>b.neckWidth,(b,v)=>b.neckWidth=v), P("Shoulder width",b=>b.shoulders,(b,v)=>b.shoulders=v),
                P("Torso length",b=>b.torsoLength,(b,v)=>b.torsoLength=v), P("Torso width",b=>b.torsoWidth,(b,v)=>b.torsoWidth=v),
                P("Torso depth",b=>b.torsoDepth,(b,v)=>b.torsoDepth=v), P("Waist width",b=>b.waist,(b,v)=>b.waist=v),
                P("Hip width",b=>b.hips,(b,v)=>b.hips=v),
                P("Shoulder slope",b=>b.shoulderSlope,(b,v)=>b.shoulderSlope=v), P("Hip depth",b=>b.hipDepth,(b,v)=>b.hipDepth=v)
            },
            new[] {
                P("Upper arm length",b=>b.upperArmLength,(b,v)=>b.upperArmLength=v), P("Forearm length",b=>b.forearmLength,(b,v)=>b.forearmLength=v),
                P("Upper arm width",b=>b.upperArmWidth,(b,v)=>b.upperArmWidth=v), P("Forearm width",b=>b.forearmWidth,(b,v)=>b.forearmWidth=v),
                P("Hand size",b=>b.hands,(b,v)=>b.hands=v),
                P("Wrist width",b=>b.wristWidth,(b,v)=>b.wristWidth=v), P("Palm width",b=>b.palmWidth,(b,v)=>b.palmWidth=v),
                P("Finger length",b=>b.fingerLength,(b,v)=>b.fingerLength=v)
            },
            new[] {
                P("Thigh length",b=>b.thighLength,(b,v)=>b.thighLength=v), P("Shin length",b=>b.shinLength,(b,v)=>b.shinLength=v),
                P("Thigh width",b=>b.thighWidth,(b,v)=>b.thighWidth=v), P("Calf width",b=>b.calfWidth,(b,v)=>b.calfWidth=v),
                P("Ankle width",b=>b.ankleWidth,(b,v)=>b.ankleWidth=v), P("Foot length",b=>b.footLength,(b,v)=>b.footLength=v),
                P("Foot width",b=>b.footWidth,(b,v)=>b.footWidth=v),
                P("Knee width",b=>b.kneeWidth,(b,v)=>b.kneeWidth=v), P("Foot height",b=>b.footHeight,(b,v)=>b.footHeight=v)
            }
        };
    }
}
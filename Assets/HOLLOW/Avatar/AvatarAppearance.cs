using System;
using UnityEngine;

namespace HollowLiving.Avatar
{
    [Serializable]
    public sealed class BodyShape
    {
        // Normalized values. Each profile is saved independently.
        public float stature=.5f, headWidth=.5f, headHeight=.5f, jaw=.5f, cheeks=.5f;
        public float noseWidth=.5f, noseLength=.5f, earSize=.5f, eyeSize=.5f, eyeSpacing=.5f, eyeHeight=.5f, brows=.5f, mouth=.5f;
        public float chinWidth=.5f, chinLength=.5f, forehead=.5f, eyeTilt=.5f, lipFullness=.5f, noseBridge=.5f;
        public float neckLength=.5f, neckWidth=.5f, shoulders=.5f, torsoLength=.5f, torsoWidth=.5f, torsoDepth=.5f, waist=.5f, hips=.5f;
        public float upperArmLength=.5f, forearmLength=.5f, upperArmWidth=.5f, forearmWidth=.5f, hands=.5f;
        public float thighLength=.5f, shinLength=.5f, thighWidth=.5f, calfWidth=.5f, ankleWidth=.5f, footLength=.5f, footWidth=.5f;
        public float shoulderSlope=.5f, hipDepth=.5f, wristWidth=.5f, palmWidth=.5f, fingerLength=.5f, kneeWidth=.5f, footHeight=.5f;
        public static BodyShape Default(bool feminine)
        {
            return feminine
                ? new BodyShape { shoulders=.38f, torsoWidth=.43f, waist=.38f, hips=.65f, upperArmWidth=.42f, thighWidth=.60f, jaw=.40f, cheeks=.56f, headWidth=.46f }
                : new BodyShape { shoulders=.62f, torsoWidth=.57f, waist=.56f, hips=.44f, upperArmWidth=.59f, jaw=.62f, headWidth=.56f };
        }
    }

    [Serializable]
    public sealed class Outfit
    {
        public int top, bottom, outer, shoes, headwear, accessory;
        public int topColor=2, bottomColor=1, outerColor=0, shoeColor=0, accessoryColor=4, headwearColor=0;
    }

    [Serializable]
    public sealed class AvatarAppearance
    {
        public string name="Alex";
        public bool feminine;
        public int hairStyle, hairColor=0, skinColor=2, eyeColor=1;
        public int maleHairStyle=-1, femaleHairStyle=-1;
        // Legacy fields are retained for existing saved appearances.
        public float faceWidth=1f, faceHeight=1f;
        public Color skin=new Color(.68f,.43f,.30f), hair=new Color(.12f,.075f,.045f);
        public Color eyes=new Color(.20f,.38f,.30f), clothing=new Color(.22f,.36f,.46f);
        public bool paletteInitialized;
        public BodyShape maleBody, femaleBody;
        public Outfit maleOutfit, femaleOutfit;
        public string voiceName="";
        public float voiceVolume=1f;
        public string personality="calm and respectful", language="ar-SA";

        public void EnsureProfiles()
        {
            if (maleBody == null && femaleBody == null)
            {
                var active=BodyShape.Default(feminine);
                active.headWidth=Mathf.InverseLerp(.85f,1.2f,faceWidth);
                active.headHeight=Mathf.InverseLerp(.85f,1.2f,faceHeight);
                if (feminine) femaleBody=active; else maleBody=active;
            }
            if (maleBody == null) maleBody=BodyShape.Default(false);
            if (femaleBody == null) femaleBody=BodyShape.Default(true);
            if (maleOutfit == null) maleOutfit=new Outfit();
            if (femaleOutfit == null) femaleOutfit=new Outfit { top=7, bottom=5, topColor=5 };
            if(maleHairStyle<0 && femaleHairStyle<0) { if(feminine) femaleHairStyle=hairStyle; else maleHairStyle=hairStyle; }
            if(maleHairStyle<0) maleHairStyle=0;
            if(femaleHairStyle<0) femaleHairStyle=1;
            if (!paletteInitialized)
            {
                skinColor=AvatarPalette.NearestSkin(skin);
                hairColor=AvatarPalette.Nearest(hair,AvatarPalette.Hair);
                eyeColor=AvatarPalette.Nearest(eyes,AvatarPalette.Eyes);
                int c=AvatarPalette.Nearest(clothing,AvatarPalette.Fabric);
                (feminine ? femaleOutfit : maleOutfit).topColor=c;
                paletteInitialized=true;
            }
        }
        public int HairStyle
        {
            get { EnsureProfiles(); return feminine ? femaleHairStyle : maleHairStyle; }
            set { EnsureProfiles(); if(feminine) femaleHairStyle=value; else maleHairStyle=value; }
        }
        public BodyShape Body { get { EnsureProfiles(); return feminine ? femaleBody : maleBody; } }
        public Outfit Clothes { get { EnsureProfiles(); return feminine ? femaleOutfit : maleOutfit; } }
    }
}
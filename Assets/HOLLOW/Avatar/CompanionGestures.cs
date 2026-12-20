using HollowLiving.AI;
using UnityEngine;

namespace HollowLiving.Avatar
{
    public sealed partial class CompanionAvatar
    {
        public const int SpeechGestureVariationCount=8*3*3*3*2;
        private static readonly float[] GestureTempoScales={.82f,1f,1.18f};
        private static readonly float[] GestureAmplitudeScales={.78f,1f,1.22f};
        private ReactionKind reactionKind=ReactionKind.Listen;
        private float reactionStart=-100, reactionDuration=3, reactionAmount;
        private float gestureClock, gestureLength, gestureEnvelope;
        private int gestureVariant, gestureAmplitude, gestureTempo, gestureSide, gestureGaze;
        private float gestureClockRate=1, gestureAmplitudeScale=1;
        private float idleNext, idleStart=-100, idleDuration, idleAmount;
        private int idleVariant=-1;

        public void React(ReactionKind kind)
        {
            reactionKind=kind; reactionStart=Time.time;
            reactionDuration=kind==ReactionKind.Greet ? 3.2f : 2.8f;
        }
        private void UpdateGestures()
        {
            bool idle=!motionTalking && motionSpeed<.08f && !motionSitting &&
                (motionActivity=="Explore" || motionActivity=="Idle" || motionActivity=="Attend" || motionActivity=="Resting");
            if(idle && Time.time>=idleNext && Time.time>=idleStart+idleDuration)
            {
                int offset=Random.Range(1,4);
                idleVariant=(idleVariant+offset)%4;
                idleStart=Time.time; idleDuration=Random.Range(1.8f,3.2f);
                idleNext=idleStart+idleDuration+Random.Range(5,12);
            }
            float idlePhase=Mathf.Clamp01((Time.time-idleStart)/Mathf.Max(.1f,idleDuration));
            float idleTarget=idle ? Mathf.Sin(idlePhase*Mathf.PI) : 0;
            idleAmount=Mathf.MoveTowards(idleAmount,idleTarget,Time.deltaTime*3);
            float age=Time.time-reactionStart;
            float t=Mathf.Clamp01(age/reactionDuration);
            reactionAmount=age<reactionDuration ? Mathf.SmoothStep(0,1,Mathf.Clamp01(t*6))*
                (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.65f)/.35f))) : 0;
            if(!motionTalking)
            {
                gestureEnvelope=Mathf.MoveTowards(gestureEnvelope,0,Time.deltaTime*5);
                gestureClock=0; gestureLength=0; return;
            }
            if(gestureLength<=0 || gestureClock>=gestureLength)
            {
                int previous=gestureVariant;
                gestureVariant=Random.Range(0,8);
                if(gestureVariant==previous) gestureVariant=(gestureVariant+Random.Range(1,8))%8;
                gestureAmplitude=Random.Range(0,3); gestureTempo=Random.Range(0,3);
                gestureSide=Random.Range(0,3); gestureGaze=Random.Range(0,2);
                gestureClockRate=GestureTempoScales[gestureTempo];
                gestureAmplitudeScale=GestureAmplitudeScales[gestureAmplitude];
                gestureLength=Random.Range(1.5f,3.1f)/gestureClockRate; gestureClock=0;
            }
            gestureClock+=Time.deltaTime;
            float p=Mathf.Clamp01(gestureClock/gestureLength);
            gestureEnvelope=Mathf.SmoothStep(0,1,Mathf.Clamp01(p*5))*
                (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((p-.72f)/.28f)));
        }
        private float GestureSideWeight(float side)
        {
            switch(gestureSide)
            {
                case 0: return side>0 ? 1 : .15f;
                case 1: return side<0 ? 1 : .15f;
                default: return .7f;
            }
        }
        private Quaternion ReactionHeadPose()
        {
            float age=Time.time-reactionStart;
            if(reactionAmount<=0)
                return Quaternion.Euler(idleAmount*2,idleAmount*(idleVariant==1?-12:idleVariant==2?12:0),idleAmount*3);
            if(reactionKind==ReactionKind.Agree || reactionKind==ReactionKind.Thanks || reactionKind==ReactionKind.Concern)
                return Quaternion.Euler(reactionAmount*Mathf.Sin(age*7)*6,0,0);
            if(reactionKind==ReactionKind.Question || reactionKind==ReactionKind.Think)
                return Quaternion.Euler(-reactionAmount*3,0,reactionAmount*8);
            if(reactionKind==ReactionKind.Greet)
                return Quaternion.Euler(reactionAmount*2,0,reactionAmount*-3);
            return Quaternion.Euler(reactionAmount*Mathf.Sin(age*5)*2+idleAmount*2,
                idleAmount*(idleVariant==1?-12:idleVariant==2?12:0),idleAmount*3);
        }
        private void ApplyReactionArm(Transform arm,Transform elbow,float side,
            ref Quaternion upper,ref Quaternion lower,ref Quaternion hand)
        {
            if(idleAmount>.001f && side>0 && (idleVariant==0 || idleVariant==3))
            {
                Vector3 target=idleVariant==0 ? new Vector3(.13f,shoulderHeight+.16f,.18f) :
                    new Vector3(-.15f,shoulderHeight-.18f,.19f);
                SolveArm(arm,elbow,side,target,out var iu,out var il);
                upper=Quaternion.Slerp(upper,iu,idleAmount);
                lower=Quaternion.Slerp(lower,il,idleAmount);
            }
            float w=reactionAmount;
            if(w<=0) return;
            float age=Time.time-reactionStart;
            Quaternion u=upper, l=lower, h=hand;
            switch(reactionKind)
            {
                case ReactionKind.Greet:
                    if(side<0) return;
                    u=Quaternion.Euler(-105,0,24);
                    l=Quaternion.Euler(-30,0,15+Mathf.Sin(age*12)*17);
                    h=Quaternion.Euler(0,0,Mathf.Sin(age*12)*22);
                    break;
                case ReactionKind.Thanks:
                case ReactionKind.Concern:
                    u=Quaternion.Euler(-28,side*8,side*12);
                    l=Quaternion.Euler(-32,0,side*8);
                    h=Quaternion.Euler(-12,0,0);
                    break;
                case ReactionKind.Think:
                    if(side<0) return;
                    SolveArm(arm,elbow,side,new Vector3(.10f,shoulderHeight+.17f,.17f),out u,out l);
                    h=Quaternion.Euler(10,0,0);
                    break;
                case ReactionKind.Point:
                    if(side<0) return;
                    u=Quaternion.Euler(-65,12,15);
                    l=Quaternion.Euler(-12,0,0);
                    h=Quaternion.Euler(0,0,0);
                    break;
                default: return;
            }
            upper=Quaternion.Slerp(upper,u,w);
            lower=Quaternion.Slerp(lower,l,w);
            hand=Quaternion.Slerp(hand,h,w);
        }
    }
}

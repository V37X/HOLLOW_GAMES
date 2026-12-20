using UnityEngine;

namespace HollowLiving.Avatar
{
    // Additive procedural motion. All distances are in the customizable rig's local space.
    public sealed partial class CompanionAvatar
    {
        private Transform leftBrow, rightBrow, leftWrist, rightWrist, leftAnkle, rightAnkle;
        private Transform[] leftFingers, rightFingers;
        private Vector3 leftBrowRest, rightBrowRest;
        private float hipHeight, shoulderHeight, upperLength, foreLength;
        private float walkWeight, sitWeight, talkWeight, readWeight, reachWeight, gazeWeight;
        private float motionSpeed, speechElapsed, speechDuration, gazeClock, gazeX, gazeY;
        private string motionActivity = "", speechText = "";
        private bool motionSitting, motionTalking;
        private GameObject book;
        private Transform pagePivot;
        private float expression, expressionTarget, pageTurn;

        private void ResetMotionRig(float hip,float shoulder,float upper,float fore)
        {
            hipHeight=hip; shoulderHeight=shoulder; upperLength=upper; foreLength=fore;
            mouthWidth=mouth.localScale.x;
            leftBrowRest=leftBrow.localPosition; rightBrowRest=rightBrow.localPosition;
            book=null; pagePivot=null; expression=expressionTarget=0;
            walkWeight=sitWeight=talkWeight=readWeight=reachWeight=gazeWeight=0;
            speechElapsed=0; gazeClock=0;
        }
        public void SetMotion(float speed,bool sitting,string activity,bool talking)
        {
            motionSpeed=Mathf.Clamp01(speed/1.1f);
            motionSitting=sitting; motionActivity=activity ?? ""; motionTalking=talking;
        }
        public void SetSpeechText(string text,float duration)
        {
            speechText=text ?? ""; speechDuration=Mathf.Max(1,duration); speechElapsed=0;
            string lower=speechText.ToLowerInvariant();
            expressionTarget=lower.Contains("sorry") || lower.Contains("آسف") || lower.Contains("اسف") ? -2 :
                lower.Contains("worried") || lower.Contains("قلق") ? -1 :
                lower.Contains("!") ? 3 : lower.Contains("?") || lower.Contains("؟") ? 1 :
                lower.Contains("thanks") || lower.Contains("thank you") || lower.Contains("سعيد") ||
                lower.Contains("شكرا") || lower.Contains("شكراً") || lower.Contains("جميل") ? 2 : 0;
        }
        private static float Ease(float value,float target,float rate)
            => Mathf.MoveTowards(value,target,Time.deltaTime*rate);
        private void LateUpdate()
        {
            if(model==null || head==null || leftWrist==null || rightWrist==null) return;
            walkWeight=Ease(walkWeight,motionSpeed,3);
            sitWeight=Ease(sitWeight,motionSitting?1:0,1.65f);
            talkWeight=Ease(talkWeight,motionTalking?1:0,4);
            readWeight=Ease(readWeight,motionActivity=="Read"?1:0,2);
            reachWeight=Ease(reachWeight,motionActivity=="Kitchen" || motionActivity=="Door"?1:0,3);
            gazeWeight=Ease(gazeWeight,motionActivity=="Window" || motionActivity=="Watch"?1:0,1.8f);
            phase+=Time.deltaTime*Mathf.Lerp(1.5f,7.2f,walkWeight);
            float stride=Mathf.Sin(phase)*walkWeight;
            float breath=Mathf.Sin(Time.time*1.8f);
            UpdateGestures();
            model.transform.localPosition=new Vector3(.018f*stride,-.32f*sitWeight+.009f*Mathf.Abs(stride)+.003f*breath,0);
            model.transform.localRotation=Quaternion.Euler(3*walkWeight+2*sitWeight+readWeight*4,
                stride*3, -stride*2+breath*.45f);
            leftLeg.localRotation=Quaternion.Euler(Mathf.Lerp(-stride*29,-75,sitWeight),0,0);
            rightLeg.localRotation=Quaternion.Euler(Mathf.Lerp(stride*29,-75,sitWeight),0,0);
            leftKnee.localRotation=Quaternion.Euler(Mathf.Lerp(Mathf.Max(0,stride)*35,75,sitWeight),0,0);
            rightKnee.localRotation=Quaternion.Euler(Mathf.Lerp(Mathf.Max(0,-stride)*35,75,sitWeight),0,0);
            float leftFoot=(stride*29-Mathf.Max(0,stride)*35)*(1-sitWeight);
            float rightFoot=(-stride*29-Mathf.Max(0,-stride)*35)*(1-sitWeight);
            leftAnkle.localRotation=Quaternion.Euler(leftFoot*.75f,0,0);
            rightAnkle.localRotation=Quaternion.Euler(rightFoot*.75f,0,0);

            // Speech gestures continue during locomotion and sitting.
            float beat=Mathf.Sin(Time.time*3.1f*gestureClockRate);
            float accent=Mathf.Abs(Mathf.Sin(Time.time*1.43f*gestureClockRate));
            PoseArm(leftArm,leftElbow,leftWrist,-1,-stride,beat,accent);
            PoseArm(rightArm,rightElbow,rightWrist,1,stride,-beat,1-accent*.6f);
            if(readWeight>.01f)
            {
                EnsureBook();
                book.SetActive(true);
                book.transform.localPosition=new Vector3(0,hipHeight+.22f,.34f);
                book.transform.localRotation=Quaternion.Euler(22+Mathf.Sin(Time.time*1.1f)*2,0,0);
                float cycle=Mathf.Repeat(Time.time,7);
                pageTurn=Mathf.SmoothStep(0,1,Mathf.Clamp01((cycle-5)/1.1f));
                if(cycle>6.1f) pageTurn=1-Mathf.SmoothStep(0,1,(cycle-6.1f)/.9f);
                if(pagePivot!=null) pagePivot.localRotation=Quaternion.Euler(0,0,165*pageTurn);
            }
            else if(book!=null) book.SetActive(false);

            gazeClock+=Time.deltaTime;
            if(gazeClock>2.2f)
            {
                gazeClock=0; gazeX=Random.Range(-1f,1f); gazeY=Random.Range(-.5f,.5f);
            }
            float yaw=gazeX*8, pitch=gazeY*4 + readWeight*19;
            if(gazeWeight>.01f) { yaw+=gazeWeight*14; pitch-=gazeWeight*3; }
            if(Camera.main!=null && (motionTalking || (!motionSitting && walkWeight<.15f && motionActivity=="Attend")))
            {
                Vector3 local=transform.InverseTransformDirection(Camera.main.transform.position-head.position);
                float eyeContact=motionTalking && gestureGaze==1 ? .62f : 1f;
                yaw+=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-42,42)*eyeContact;
                if(motionTalking && gestureGaze==1) yaw+=Mathf.Sin(Time.time*1.1f)*12;
                pitch-=Mathf.Clamp(local.y*6,-8,8);
            }
            var headPose=Quaternion.Euler(pitch+talkWeight*beat*2,yaw,talkWeight*beat*2+expression*2);
            headPose*=ReactionHeadPose();
            head.localRotation=Quaternion.Slerp(head.localRotation,headPose,Time.deltaTime*5);
            float blink=Mathf.Repeat(Time.time,4.7f)>4.54f ? .10f : 1;
            leftEye.localScale=new Vector3(1,blink,1); rightEye.localScale=new Vector3(1,blink,1);
            leftEye.localRotation=Quaternion.Euler(-gazeY*3,gazeX*5,0);
            rightEye.localRotation=Quaternion.Euler(-gazeY*3,gazeX*5,0);
            expression=Ease(expression,motionTalking?expressionTarget:0,4);
            float browLift=talkWeight*(.002f+.002f*beat)+Mathf.Abs(expression)*.002f;
            float browConcern=Mathf.Max(0,-expression);
            leftBrow.localPosition=leftBrowRest+Vector3.up*browLift;
            rightBrow.localPosition=rightBrowRest+Vector3.up*browLift*.75f;
            leftBrow.localRotation=Quaternion.Euler(0,0,-talkWeight*beat*4-expression*2+browConcern*9);
            rightBrow.localRotation=Quaternion.Euler(0,0,talkWeight*beat*4+expression*2-browConcern*9);

            if(motionTalking) speechElapsed+=Time.deltaTime;
            else speechElapsed=0;
            float open=0, wide=1;
            if(motionTalking && speechText.Length>0)
            {
                int index=Mathf.Clamp((int)(speechElapsed/Mathf.Max(1,speechDuration)*speechText.Length),0,speechText.Length-1);
                char c=speechText[index];
                if(!char.IsWhiteSpace(c) && !char.IsPunctuation(c))
                {
                    open=.3f+.7f*Mathf.Abs(Mathf.Sin(speechElapsed*12));
                    wide="ouو".IndexOf(char.ToLowerInvariant(c))>=0 ? .76f : 1.04f;
                }
            }
            var mouthSize=mouth.localScale;
            mouthSize.y=mouthHeight*(1+open*talkWeight*.95f);
            mouthSize.x=mouthWidth*(1+(wide-1)*talkWeight+Mathf.Max(0,expression-1)*.10f-Mathf.Max(0,-expression)*.04f);
            mouth.localScale=mouthSize;
        }
        private void PoseArm(Transform arm,Transform elbow,Transform wrist,float side,float swing,float beat,float accent)
        {
            Quaternion upper=Quaternion.Euler(swing*22+sitWeight*-14,0,side*8);
            Quaternion lower=Quaternion.Euler(-9,0,0);
            Quaternion hand=Quaternion.identity;
            float gesture=talkWeight*gestureEnvelope*GestureSideWeight(side)*gestureAmplitudeScale;
            float upperX=-32-12*beat, upperY=side*8, upperZ=side*(15+10*accent);
            float lowerX=-36-10*beat, lowerY=side*9, lowerZ=side*8;
            float handX=gesture*beat*12, handZ=side*gesture*12;
            switch(gestureVariant)
            {
                case 1: upperX=-20-8*beat; upperZ=side*42; lowerX=-24; handZ=side*32; break; // palms up
                case 2: upperX=-56-10*beat; upperY=side*16; upperZ=side*24; lowerX=-18; handX=-14; break; // emphasis
                case 3: upperX=-18-6*beat; upperY=-side*12; upperZ=side*10; lowerX=-58; handZ=-side*8; break; // close to chest
                case 4: upperX=-46-9*beat; upperY=side*12; upperZ=side*35; lowerX=-34; handZ=side*22; break; // broad explanation
                case 5: upperX=-16-24*Mathf.Abs(beat); upperZ=side*7; lowerX=-25; handX=-18*Mathf.Abs(beat); handZ=side*6; break; // rhythmic beat
                case 6: upperX=-58-4*beat; upperY=side*8; upperZ=side*31; lowerX=-31; handZ=side*24; break; // shrug
                case 7: upperX=-28-5*beat; upperY=-side*5; upperZ=side*17; lowerX=-48; handX=-7; handZ=side*10; break; // reassuring
            }
            var gestUpper=Quaternion.Euler(upperX,upperY,upperZ);
            var gestLower=Quaternion.Euler(lowerX,lowerY,lowerZ);
            upper=Quaternion.Slerp(upper,gestUpper,gesture);
            lower=Quaternion.Slerp(lower,gestLower,gesture);
            hand=Quaternion.Euler(handX*gestureAmplitudeScale,0,handZ*gestureAmplitudeScale);
            float work=Mathf.Max(readWeight,reachWeight*.7f)*(1-talkWeight*.6f);
            if(work>.001f)
            {
                Vector3 target=readWeight>=reachWeight
                    ? new Vector3(side*.12f,hipHeight+.22f,.32f)
                    : new Vector3(side*.16f,shoulderHeight-.32f,.40f);
                if(motionActivity=="Door" && side>0) target=new Vector3(.22f,shoulderHeight-.14f,.48f);
                if(side>0 && readWeight>=reachWeight) target+=new Vector3(0,.10f*pageTurn,.03f*pageTurn);
                SolveArm(arm,elbow,side,target,out var reachUpper,out var reachLower);
                upper=Quaternion.Slerp(upper,reachUpper,work);
                lower=Quaternion.Slerp(lower,reachLower,work);
                hand=Quaternion.Slerp(hand,Quaternion.Euler(15,0,0),work);
            }
            ApplyReactionArm(arm,elbow,side,ref upper,ref lower,ref hand);
            float blend=1-Mathf.Exp(-Time.deltaTime*9);
            arm.localRotation=Quaternion.Slerp(arm.localRotation,upper,blend);
            elbow.localRotation=Quaternion.Slerp(elbow.localRotation,lower,blend);
            wrist.localRotation=Quaternion.Slerp(wrist.localRotation,hand,blend);
            var fingers=side<0 ? leftFingers : rightFingers;
            for(int i=0;i<fingers.Length;i++)
            {
                float curl=7+readWeight*20+reachWeight*12+talkWeight*(5+accent*8)*(1-i*.08f);
                fingers[i].localRotation=Quaternion.Slerp(fingers[i].localRotation,Quaternion.Euler(curl,0,0),blend);
            }
        }
        private void SolveArm(Transform arm,Transform elbow,float side,Vector3 target,out Quaternion upper,out Quaternion lower)
        {
            Vector3 delta=target-arm.localPosition;
            float distance=Mathf.Clamp(delta.magnitude,.04f,upperLength+foreLength-.001f);
            Vector3 direction=delta.sqrMagnitude>.0001f ? delta.normalized : Vector3.forward;
            Vector3 pole=new Vector3(side,-.7f,-.15f);
            pole=Vector3.ProjectOnPlane(pole,direction).normalized;
            float along=(upperLength*upperLength-foreLength*foreLength+distance*distance)/(2*distance);
            float bend=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
            Vector3 first=direction*along+pole*bend;
            Vector3 second=direction*distance-first;
            upper=Quaternion.FromToRotation(Vector3.down,first.normalized);
            Quaternion fore=Quaternion.FromToRotation(Vector3.down,second.normalized);
            lower=Quaternion.Inverse(upper)*fore;
        }
        private float mouthWidth;
        private void EnsureBook()
        {
            if(book!=null) return;
            book=new GameObject("Reading book"); book.transform.SetParent(model.transform,false);
            BookPart(new Vector3(-.105f,0,0),new Vector3(.21f,.025f,.27f),new Color(.23f,.16f,.10f));
            BookPart(new Vector3(.105f,0,0),new Vector3(.21f,.025f,.27f),new Color(.23f,.16f,.10f));
            BookPart(new Vector3(-.105f,.022f,0),new Vector3(.20f,.025f,.25f),new Color(.92f,.86f,.72f));
            BookPart(new Vector3(.105f,.022f,0),new Vector3(.20f,.025f,.25f),new Color(.92f,.86f,.72f));
            var pivot=new GameObject("Turning page"); pivot.transform.SetParent(book.transform,false);
            pivot.transform.localPosition=new Vector3(0,.039f,0); pagePivot=pivot.transform;
            var page=GameObject.CreatePrimitive(PrimitiveType.Cube); page.transform.SetParent(pagePivot,false);
            page.transform.localPosition=new Vector3(.10f,0,0); page.transform.localScale=new Vector3(.20f,.003f,.245f);
            var collider=page.GetComponent<Collider>(); collider.enabled=false; Destroy(collider);
            Colorize(page.GetComponent<Renderer>(),new Color(.95f,.90f,.78f));
        }
        private void BookPart(Vector3 position,Vector3 scale,Color color)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(book.transform,false);
            part.transform.localPosition=position; part.transform.localScale=scale;
            var collider=part.GetComponent<Collider>(); collider.enabled=false; Destroy(collider);
            Colorize(part.GetComponent<Renderer>(),color);
        }
    }
}

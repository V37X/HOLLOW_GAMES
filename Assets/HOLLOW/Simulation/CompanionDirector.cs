using System;
using System.Collections;
using HollowLiving.Avatar;
using HollowLiving.Builder;
using HollowLiving.Core;
using HollowLiving.Diagnostics;
using HollowLiving.SaveSystem;
using HollowLiving.Voice;
using HollowLiving.AI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HollowLiving.Simulation
{
    public sealed class CompanionDirector : MonoBehaviour
    {
        private ApartmentWorld world;
        private AvatarAppearance appearance;
        private CompanionAvatar avatar;
        private CharacterController body;
        private SpeechOutput speech;
        private Vector3 goal, seatPosition, seatApproach;
        private Quaternion seatRotation, approachRotation;
        private float nextDecision, attentionUntil, speakingUntil, speechStart, stuckTime, seatBlend, speed, doorReachUntil;
        private bool previewActive, hasSeat, sitting, leavingSeat, arrived, audioExpected, heardSpeech;
        private string activity="Resting", requested="", task="Explore", speechText="";
        public AvatarAppearance Appearance => appearance;
        public string Activity => activity;

        private IEnumerator Start()
        {
            yield return null;
            BootDebugOverlay.MarkStage("Creating companion avatar");
            try
            {
                world=GetComponent<ApartmentWorld>();
                speech=GetComponent<SpeechOutput>();
                appearance=LocalJsonStore.Read("companion.json",()=>new AvatarAppearance());
                appearance.EnsureProfiles();
                var root=new GameObject("Companion");
                root.transform.SetParent(transform,false); root.transform.localPosition=new Vector3(1,.03f,1);
                body=root.AddComponent<CharacterController>();
                body.height=1.8f; body.radius=.22f; body.center=new Vector3(0,.9f,0);
                avatar=root.AddComponent<CompanionAvatar>(); avatar.Configure(appearance);
                UpdateBodySize(); nextDecision=Time.time+3;
                world.PlanChanged+=OnPlanChanged;
                BootDebugOverlay.MarkStage("Companion ready; boot complete");
            }
            catch (Exception e) { Debug.LogException(e, this); }
        }
        private void OnDestroy() { if(world!=null) world.PlanChanged-=OnPlanChanged; }
        private void OnPlanChanged()
        {
            if(body!=null && !body.enabled)
            {
                body.transform.position=seatApproach;
                body.enabled=true;
            }
            seatBlend=0; sitting=leavingSeat=hasSeat=arrived=false;
            speed=0; nextDecision=0;
        }
        public void SaveAppearance(bool rebuild=true)
        {
            if(appearance==null) return;
            appearance.EnsureProfiles(); LocalJsonStore.Write("companion.json",appearance);
            if(rebuild) RefreshAvatar();
        }
        public void SetPreviewActive(bool active)
        {
            previewActive=active;
            if(body!=null) body.gameObject.SetActive(!active);
        }
        public void RefreshAvatar()
        {
            if(appearance==null) return;
            avatar?.Configure(appearance); UpdateBodySize();
        }
        private void UpdateBodySize()
        {
            if(body==null || avatar==null) return;
            body.height=avatar.Height; body.center=new Vector3(0,body.height*.5f,0);
        }
        public void Attend() { attentionUntil=Time.time+5; }
        public void SpeakFor(string text,bool expectAudio=true)
        {
            speechText=text??"";
            float duration=Mathf.Clamp(speechText.Length/13f,1,40);
            speechStart=Time.time; speakingUntil=Time.time+duration;
            audioExpected=expectAudio; heardSpeech=false;
            avatar?.SetSpeechText(speechText,duration);
            Attend();
        }
        public void RequestActivity(string value) { requested=value; nextDecision=0; }
        public void ReactToUser(string text,bool allowActivity=true)
        {
            var intent=CompanionIntent.Parse(text);
            avatar?.React(intent.Reaction);
            if(allowActivity && !string.IsNullOrEmpty(intent.Activity)) RequestActivity(intent.Activity);
        }

        private void Decide()
        {
            Vector2 half=world.Current.floorSize*.5f;
            task=string.IsNullOrEmpty(requested)
                ? new[]{"Explore","Read","Sit","Window","Kitchen","Watch"}[Random.Range(0,6)] : requested;
            requested="";
            goal=new Vector3(Random.Range(-half.x+.7f,half.x-.7f),0,Random.Range(-half.y+.7f,half.y-.7f));
            hasSeat=false; arrived=false;
            if(task=="Idle") goal=transform.InverseTransformPoint(body.transform.position);
            string target=task=="Sit" ? "sofa" : task=="Read" ? "chair" :
                task=="Kitchen" ? "kitchen" : task=="Watch" ? "tv" : "";
            bool found=false;
            if(target!="" && world.Current.furniture!=null)
            {
                foreach(var item in world.Current.furniture)
                {
                    if(item==null || item.catalogId!=target) continue;
                    goal=item.position+item.rotation*new Vector3(0,0,-1.25f);
                    if(task=="Sit" || task=="Read")
                    {
                        hasSeat=true;
                        seatPosition=transform.TransformPoint(item.position+Vector3.up*.03f);
                        seatRotation=transform.rotation*item.rotation*Quaternion.Euler(0,180,0);
                    }
                    found=true; break;
                }
            }
            if(task=="Window" && world.Current.walls!=null)
            {
                foreach(var wall in world.Current.walls)
                {
                    if(wall?.openings==null) continue;
                    foreach(var opening in wall.openings)
                    {
                        if(opening==null || opening.sill<=0) continue;
                        Vector2 delta=wall.end-wall.start;
                        if(delta.sqrMagnitude<.01f) continue;
                        Vector2 mid=wall.start+delta.normalized*(opening.offset+opening.width*.5f);
                        Vector2 inward=new Vector2(-delta.y,delta.x).normalized;
                        if(Vector2.Dot(inward,-mid)<0) inward=-inward;
                        Vector2 p=mid+inward*.9f; goal=new Vector3(p.x,0,p.y);
                        found=true; break;
                    }
                    if(found) break;
                }
            }
            if(!found && task!="Explore" && task!="Follow" && task!="Idle") task="Read";
            goal.x=Mathf.Clamp(goal.x,-half.x+.4f,half.x-.4f);
            goal.z=Mathf.Clamp(goal.z,-half.y+.4f,half.y-.4f);
            stuckTime=0; nextDecision=Time.time+(task=="Follow"?15:Random.Range(18,32));
        }
        private void BeginSeat(Transform root)
        {
            seatApproach=root.position; approachRotation=root.rotation;
            body.enabled=false; sitting=true; leavingSeat=false;
        }
        private void UpdateSeat(Transform root)
        {
            seatBlend=Mathf.MoveTowards(seatBlend,leavingSeat?0:1,Time.deltaTime*1.35f);
            float t=seatBlend*seatBlend*(3-2*seatBlend);
            root.position=Vector3.Lerp(seatApproach,seatPosition,t);
            root.rotation=Quaternion.Slerp(approachRotation,seatRotation,t);
            if(leavingSeat && seatBlend<=0)
            {
                sitting=leavingSeat=false; body.enabled=true; arrived=false;
            }
        }
        private Vector3 Steer(Transform root,Vector3 direction)
        {
            Vector3 forward=direction.normalized;
            Vector3 origin=root.position+Vector3.up*.85f+forward*.30f;
            if(!Physics.SphereCast(origin,.15f,forward,out var hit,.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                return forward;
            var door=hit.collider.GetComponentInParent<DoorHinge>();
            if(door!=null && !door.IsOpen) { door.Toggle(); doorReachUntil=Time.time+.8f; return forward; }
            Vector3 tangent=Vector3.Cross(Vector3.up,hit.normal).normalized;
            if(Vector3.Dot(tangent,forward)<0) tangent=-tangent;
            return (tangent+forward*.25f).normalized;
        }
        private void Update()
        {
            if(previewActive || avatar==null || world==null || world.Current==null) return;
            Transform root=body.transform;
            bool talking=Time.time<speakingUntil;
            if(audioExpected && speech!=null && speech.HasSpeechEngine)
            {
                if(speech.IsSpeaking) heardSpeech=true;
                talking=speech.IsSpeaking || (!heardSpeech && Time.time<speechStart+.8f);
            }
            if(sitting && (Time.time>=nextDecision || !string.IsNullOrEmpty(requested))) leavingSeat=true;
            if(sitting)
            {
                UpdateSeat(root); speed=0; activity=leavingSeat?"Standing":task;
                avatar.SetMotion(0,!leavingSeat,activity,talking); return;
            }
            if(Time.time>=nextDecision || !string.IsNullOrEmpty(requested)) Decide();
            if(task=="Follow" && Camera.main!=null)
            {
                Vector3 toward=Camera.main.transform.position-root.position; toward.y=0;
                Vector3 target=root.position+toward.normalized*Mathf.Max(0,toward.magnitude-1.5f);
                goal=transform.InverseTransformPoint(target); arrived=toward.magnitude<=1.8f;
            }
            Vector3 direction=transform.TransformPoint(goal)-root.position; direction.y=0;
            float distance=direction.magnitude;
            if(distance>.30f && !arrived)
            {
                Vector3 steering=Steer(root,direction);
                if(steering.sqrMagnitude>.01f)
                    root.rotation=Quaternion.Slerp(root.rotation,Quaternion.LookRotation(steering),Time.deltaTime*4);
                speed=Mathf.MoveTowards(speed,Mathf.Min(1.1f,distance*2),Time.deltaTime*2);
                Vector3 before=root.position;
                body.Move(steering*(speed*Time.deltaTime)+Vector3.down*(2*Time.deltaTime));
                stuckTime=Vector3.Distance(before,root.position)<.15f*Time.deltaTime ? stuckTime+Time.deltaTime : 0;
                if(stuckTime>2) nextDecision=0;
                activity=Time.time<doorReachUntil?"Door":"Walking";
            }
            else
            {
                speed=Mathf.MoveTowards(speed,0,Time.deltaTime*3); arrived=true;
                activity=task;
                if(hasSeat)
                {
                    hasSeat=false; BeginSeat(root);
                }
                else if((talking || Time.time<attentionUntil) && Camera.main!=null)
                {
                    Vector3 dir=Camera.main.transform.position-root.position; dir.y=0;
                    if(dir.sqrMagnitude>.2f)
                        root.rotation=Quaternion.Slerp(root.rotation,Quaternion.LookRotation(dir),Time.deltaTime*2.5f);
                    if(task=="Explore") activity="Attend";
                }
            }
            avatar.SetMotion(speed,sitting,activity,talking);
        }
    }
}

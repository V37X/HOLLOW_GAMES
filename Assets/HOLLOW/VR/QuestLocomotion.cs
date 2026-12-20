using HollowLiving.Builder;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.VR
{
    public sealed class QuestLocomotion : MonoBehaviour
    {
        [SerializeField] private Transform head, aim;
        private CharacterController body;
        private InputAction move, turn, teleport;
        private bool turnReady=true, editing;
        private Vector3 velocity, standPosition;
        private float vertical;
        public bool IsSeated { get; private set; }
        public bool SmoothTurn { get; private set; }
        public bool TeleportEnabled { get; private set; }
        public float Speed { get; private set; }
        public void Configure(Transform cameraTransform,Transform pointer) { head=cameraTransform; aim=pointer; }
        public void SetEditing(bool value) { editing=value; }
        public void SetSmoothTurn(bool value) { SmoothTurn=value; PlayerPrefs.SetInt("Hollow.SmoothTurn",value?1:0); }
        public void SetTeleport(bool value) { TeleportEnabled=value; PlayerPrefs.SetInt("Hollow.Teleport",value?1:0); }
        public void SetSpeed(float value) { Speed=Mathf.Clamp(value,.8f,2.5f); PlayerPrefs.SetFloat("Hollow.WalkSpeed",Speed); }
        private void Awake()
        {
            body=GetComponent<CharacterController>() ?? gameObject.AddComponent<CharacterController>();
            body.radius=.22f; body.height=1.7f; body.center=new Vector3(0,.85f,0);
            SmoothTurn=PlayerPrefs.GetInt("Hollow.SmoothTurn",0)!=0;
            TeleportEnabled=PlayerPrefs.GetInt("Hollow.Teleport",1)!=0;
            Speed=PlayerPrefs.GetFloat("Hollow.WalkSpeed",1.6f);
            move=new InputAction("Move",InputActionType.Value,"<XRController>{LeftHand}/thumbstick");
            move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            turn=new InputAction("Turn",InputActionType.Value,"<XRController>{RightHand}/thumbstick/x");
            turn.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/q").With("Positive","<Keyboard>/e");
            teleport=new InputAction("Teleport",InputActionType.Button,"<XRController>{RightHand}/triggerPressed");
            teleport.AddBinding("<Mouse>/rightButton"); teleport.AddBinding("<HandInteraction>{RightHand}/pointerActivated");
        }
        private void OnEnable() { move?.Enable(); turn?.Enable(); teleport?.Enable(); }
        private void OnDisable() { move?.Disable(); turn?.Disable(); teleport?.Disable(); velocity=Vector3.zero; }
        private void OnDestroy() { move?.Dispose(); turn?.Dispose(); teleport?.Dispose(); }
        private void FitCapsule()
        {
            Vector3 local=transform.InverseTransformPoint(head.position);
            float height=Mathf.Clamp(local.y+.08f,1.1f,2.2f);
            body.height=height; body.center=new Vector3(local.x,height*.5f,local.z);
        }
        private bool ClearAt(Vector3 floor,Vector3 horizontalHeadOffset)
        {
            float height=Mathf.Clamp(head.position.y-transform.position.y+.08f,1.1f,2.2f);
            Vector3 bottom=floor+horizontalHeadOffset+Vector3.up*(body.radius+.035f);
            Vector3 top=floor+horizontalHeadOffset+Vector3.up*(height-body.radius);
            foreach(var col in Physics.OverlapCapsule(bottom,top,body.radius,~0,QueryTriggerInteraction.Ignore))
                if(col!=body && !col.transform.IsChildOf(transform)) return false;
            return true;
        }
        public bool TrySit(Transform seat,float seatHeight)
        {
            if(IsSeated || head==null || seat==null) return false;
            Vector3 distance=seat.position-head.position; distance.y=0; if(distance.sqrMagnitude>5.29f) return false;
            standPosition=transform.position;
            Vector3 target=seat.TransformPoint(new Vector3(0,seatHeight,-.04f));
            Vector3 facing=-seat.forward; facing.y=0;
            Vector3 current=head.forward; current.y=0;
            body.enabled=false;
            if(facing.sqrMagnitude>.01f && current.sqrMagnitude>.01f)
                transform.RotateAround(head.position,Vector3.up,Vector3.SignedAngle(current,facing,Vector3.up));
            transform.position+=new Vector3(target.x-head.position.x,target.y+.78f-head.position.y,target.z-head.position.z);
            IsSeated=true; velocity=Vector3.zero; vertical=0;
            return true;
        }
        public bool Stand()
        {
            if(!IsSeated || head==null) return false;
            Vector3 offset=head.position-transform.position; offset.y=0;
            Vector3 destination=standPosition;
            if(!ClearAt(destination,offset))
            {
                destination=new Vector3(head.position.x,standPosition.y,head.position.z)-offset;
                if(!ClearAt(destination,offset)) return false;
            }
            transform.position=destination; IsSeated=false; vertical=0; velocity=Vector3.zero;
            FitCapsule(); body.enabled=true; return true;
        }
        private void Update()
        {
            if(head==null) return;
            float x=turn.ReadValue<float>();
            if(!editing)
            {
                if(SmoothTurn) transform.RotateAround(head.position,Vector3.up,x*65*Time.deltaTime);
                else
                {
                    if(Mathf.Abs(x)<.3f) turnReady=true;
                    if(turnReady && Mathf.Abs(x)>.7f) { transform.RotateAround(head.position,Vector3.up,Mathf.Sign(x)*30); turnReady=false; }
                }
            }
            if(IsSeated) return;
            FitCapsule();
            Vector3 forward=head.forward; forward.y=0; forward.Normalize();
            Vector3 right=Vector3.Cross(Vector3.up,forward);
            Vector2 input=Vector2.ClampMagnitude(move.ReadValue<Vector2>(),1);
            Vector3 desired=(forward*input.y+right*input.x)*Speed;
            velocity=Vector3.MoveTowards(velocity,desired,6*Time.deltaTime);
            if(body.isGrounded && vertical<0) vertical=-.5f;
            else vertical=Mathf.Max(-12,vertical-9.81f*Time.deltaTime);
            body.Move((velocity+Vector3.up*vertical)*Time.deltaTime);
            if(!editing && TeleportEnabled && teleport.WasPressedThisFrame() && aim!=null &&
                Physics.Raycast(aim.position,aim.forward,out var hit,15) && hit.collider.GetComponent<ApartmentFloor>()!=null)
            {
                Vector3 offset=head.position-transform.position; offset.y=0;
                Vector3 destination=hit.point-offset+Vector3.up*.025f;
                if(ClearAt(destination,offset))
                {
                    body.enabled=false; transform.position=destination; body.enabled=true;
                    velocity=Vector3.zero; vertical=0;
                }
            }
        }
    }
}
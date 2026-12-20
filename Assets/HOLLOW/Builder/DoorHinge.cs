using HollowLiving.Living;
using UnityEngine;

namespace HollowLiving.Builder
{
    public sealed class DoorHinge : MonoBehaviour
    {
        private WallOpening opening;
        private Quaternion closedRotation;
        public bool IsOpen => opening!=null && opening.doorOpen;
        public void Configure(WallOpening data,Quaternion rotation)
        {
            opening=data; closedRotation=rotation; Apply();
        }
        public void Toggle()
        {
            if(opening==null) return;
            opening.doorOpen=!opening.doorOpen;
        }
        private void Update()
        {
            if(opening==null) return;
            var target=closedRotation*Quaternion.Euler(0,opening.doorOpen?-90:0,0);
            transform.localRotation=Quaternion.RotateTowards(transform.localRotation,target,240*Time.deltaTime);
        }
        private void Apply()
        {
            transform.localRotation=closedRotation*Quaternion.Euler(0,opening.doorOpen ? -90 : 0,0);
        }
    }
}

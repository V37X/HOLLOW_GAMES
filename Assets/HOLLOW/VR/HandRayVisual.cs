using UnityEngine;

namespace HollowLiving.VR
{
    public sealed class HandRayVisual : MonoBehaviour
    {
        private LineRenderer line;
        private Material material;
        private void Awake()
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.positionCount = 2; line.useWorldSpace = true;
            line.startWidth = .006f; line.endWidth = .003f;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                material = new Material(shader);
                material.color = new Color(.32f,.8f,1,.8f);
                line.sharedMaterial = material;
            }
        }
        private void LateUpdate()
        {
            Vector3 end = Physics.Raycast(transform.position,transform.forward,out var hit,12)
                ? hit.point : transform.position + transform.forward*12;
            line.SetPosition(0,transform.position); line.SetPosition(1,end);
        }
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
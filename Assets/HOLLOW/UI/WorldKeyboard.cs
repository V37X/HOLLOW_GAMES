using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.UI
{
    public sealed class WorldKeyboard : MonoBehaviour
    {
        private GameObject panel;
        private Transform aim;
        private InputAction click;
        private TextMesh preview;
        private string value;
        private Action<string> accept;
        private Action cancel;
        private readonly System.Collections.Generic.Dictionary<Collider,string> keys = new System.Collections.Generic.Dictionary<Collider,string>();
        private float ready;
        public void SetAim(Transform value) { aim=value; }
        private void Awake()
        {
            click=new InputAction("Keyboard select",InputActionType.Button,"<XRController>{RightHand}/triggerPressed");
            click.AddBinding("<Mouse>/leftButton"); click.AddBinding("<HandInteraction>{RightHand}/pointerActivated"); click.Enable();
        }
        public void Show(string initial, Action<string> onAccept, Action onCancel)
        {
            Hide(); value=initial??""; accept=onAccept; cancel=onCancel;
            var camera=Camera.main; if(camera==null) return;
            Vector3 forward=camera.transform.forward; forward.y=0; forward.Normalize();
            panel=new GameObject("Text entry"); panel.transform.position=camera.transform.position+forward*1.6f;
            panel.transform.rotation=Quaternion.LookRotation(forward,Vector3.up);
            preview=Label(panel.transform,value,new Vector3(0,.48f,-.04f),.005f);
            string[] rows={"1234567890","QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
            for(int y=0;y<rows.Length;y++) for(int x=0;x<rows[y].Length;x++)
                Key(rows[y][x].ToString(),new Vector3((x-(rows[y].Length-1)*.5f)*.13f,.32f-y*.17f,-.03f));
            Key("Space",new Vector3(-.48f,-.41f,-.03f)); Key("Erase",new Vector3(-.16f,-.41f,-.03f));
            Key("Done",new Vector3(.16f,-.41f,-.03f)); Key("Cancel",new Vector3(.48f,-.41f,-.03f));
            ready=Time.unscaledTime+.3f;
        }
        private void Key(string key,Vector3 pos)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.transform.SetParent(panel.transform,false);
            go.transform.localPosition=pos; go.transform.localScale=new Vector3(key.Length > 1 ? .29f : .115f,.13f,.04f);
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor",new Color(.16f,.29f,.39f));
            tint.SetColor("_Color",new Color(.16f,.29f,.39f));
            go.GetComponent<Renderer>().SetPropertyBlock(tint);
            keys[go.GetComponent<Collider>()]=key; Label(panel.transform,key,pos+new Vector3(0,0,-.04f),.0038f);
        }
        private static TextMesh Label(Transform parent,string text,Vector3 pos,float size)
        {
            var go=new GameObject("Label"); go.transform.SetParent(parent,false); go.transform.localPosition=pos;
            var m=go.AddComponent<TextMesh>(); m.text=text; m.fontSize=48; m.characterSize=size;
            m.anchor=TextAnchor.MiddleCenter; m.alignment=TextAlignment.Center; m.color=Color.white; return m;
        }
        private void Update()
        {
            if(panel==null || Time.unscaledTime<ready || !click.WasPressedThisFrame()) return;
            var origin=aim!=null?aim:Camera.main!=null?Camera.main.transform:transform;
            if(!Physics.Raycast(origin.position,origin.forward,out var hit,10) || !keys.TryGetValue(hit.collider,out string key)) return;
            if(key=="Done") { var callback=accept; string text=value; Hide(); callback?.Invoke(text); return; }
            if(key=="Cancel") { var callback=cancel; Hide(); callback?.Invoke(); return; }
            if(key=="Erase") { if(value.Length>0) value=value.Substring(0,value.Length-1); }
            else if(value.Length<160) value+=key=="Space"?" ":key.ToLowerInvariant();
            preview.text=value.Length>42?"…"+value.Substring(value.Length-42):value;
        }
        public void Hide() { if(panel!=null) { panel.SetActive(false); Destroy(panel); panel=null; } keys.Clear(); }
        private void OnDestroy() { click?.Dispose(); Hide(); }
    }
}

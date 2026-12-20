using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.UI
{
    public sealed class MenuEntry
    {
        public string label;
        public Action action;
        public MenuEntry(string label, Action action) { this.label=label; this.action=action; }
    }
    public sealed class WorldMenu : MonoBehaviour
    {
        private GameObject panel;
        private Transform aim;
        private InputAction click;
        private readonly Dictionary<Collider,Action> buttons=new Dictionary<Collider,Action>();
        public void SetAim(Transform value) { aim=value; }
        private void Awake()
        {
            click=new InputAction("Menu select", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            click.AddBinding("<Mouse>/leftButton"); click.AddBinding("<HandInteraction>{RightHand}/pointerActivated"); click.Enable();
        }
        public void Show(string title, List<MenuEntry> entries)
        {
            ShowPage(title,entries,0);
        }
        private void ShowPage(string title,List<MenuEntry> entries,int page)
        {
            Hide();
            int pageSize=entries.Count>10?8:10;
            int pages=Mathf.CeilToInt(entries.Count/(float)pageSize);
            var visible=entries.GetRange(page*pageSize,Mathf.Min(pageSize,entries.Count-page*pageSize));
            if(page>0) visible.Add(new MenuEntry("Previous",()=>ShowPage(title,entries,page-1)));
            if(page+1<pages) visible.Add(new MenuEntry("Next",()=>ShowPage(title,entries,page+1)));
            var camera=Camera.main;
            if(camera==null) return;
            Vector3 forward=camera.transform.forward; forward.y=0;
            if(forward.sqrMagnitude<.01f) forward=Vector3.forward;
            forward.Normalize();
            panel=new GameObject("Hollow Menu");
            panel.transform.position=camera.transform.position+forward*1.65f;
            panel.transform.rotation=Quaternion.LookRotation(forward,Vector3.up);
            var background=GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.name="Panel"; background.transform.SetParent(panel.transform,false);
            background.transform.localScale=new Vector3(1.25f,1.15f,.025f);
            Tint(background,new Color(.08f,.12f,.18f));
            var bgCollider=background.GetComponent<Collider>(); bgCollider.enabled=false;
            Label(panel.transform,title+(pages>1?"  "+(page+1)+"/"+pages:""),new Vector3(0,.49f,-.035f),.006f);
            for(int i=0;i<visible.Count;i++)
            {
                int col=i%2, row=i/2;
                var button=GameObject.CreatePrimitive(PrimitiveType.Cube);
                button.name=visible[i].label; button.transform.SetParent(panel.transform,false);
                button.transform.localPosition=new Vector3(col==0?-.30f:.30f,.32f-row*.19f,-.04f);
                button.transform.localScale=new Vector3(.56f,.15f,.045f);
                Tint(button,new Color(.18f,.32f,.42f));
                buttons[button.GetComponent<Collider>()]=visible[i].action;
                Label(panel.transform,visible[i].label,button.transform.localPosition+new Vector3(0,0,-.035f),.0036f);
            }
        }
        private static void Tint(GameObject go, Color color)
        {
            var block=new MaterialPropertyBlock(); block.SetColor("_BaseColor",color); block.SetColor("_Color",color);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
        }
        private static void Label(Transform parent,string text,Vector3 pos,float size)
        {
            var go=new GameObject("Label"); go.transform.SetParent(parent,false); go.transform.localPosition=pos;
            var mesh=go.AddComponent<TextMesh>(); mesh.text=text; mesh.fontSize=48; mesh.characterSize=size;
            mesh.anchor=TextAnchor.MiddleCenter; mesh.alignment=TextAlignment.Center; mesh.color=Color.white;
        }
        public void Hide()
        {
            if(panel!=null) { panel.SetActive(false); Destroy(panel); panel=null; }
            buttons.Clear();
        }
        private void Update()
        {
            if(panel==null || !click.WasPressedThisFrame()) return;
            var origin=aim!=null?aim:Camera.main!=null?Camera.main.transform:transform;
            if(Physics.Raycast(origin.position,origin.forward,out var hit,10) && buttons.TryGetValue(hit.collider,out var action)) action?.Invoke();
        }
        private void OnDestroy() { click?.Dispose(); Hide(); }
    }
}

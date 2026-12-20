using System.Collections.Generic;
using HollowLiving.AI;
using HollowLiving.Avatar;
using HollowLiving.AI.Providers;
using HollowLiving.Builder;
using HollowLiving.Furniture;
using HollowLiving.Living;
using HollowLiving.Simulation;
using HollowLiving.Diagnostics;
using HollowLiving.UI;
using HollowLiving.Voice;
using HollowLiving.VR;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.Core
{
    [DefaultExecutionOrder(-100)]
    public sealed class LivingExperience : MonoBehaviour
    {
        public enum Mode { Explore, Furniture, Build, Companion }
        [SerializeField] private Transform aim, rig, head;
        private ApartmentWorld world;
        private FurniturePlacementController furniture;
        private FurnitureUse furnitureUse;
        private StructureEditor structure;
        private QuestLocomotion locomotion;
        private AIProviderManager providers;
        private CompanionDirector companion;
        private ConversationController conversation;
        private VoiceInput voice;
        private WorldMenu menu;
        private WorldKeyboard keyboard;
        private CompanionAvatar appearancePreview;
        private InputAction menuAction;
        private bool menuOpen;
        private Mode mode;
        private TextMesh status;
        public void Configure(Transform pointer, Transform origin, Transform camera) { aim=pointer; rig=origin; head=camera; }
        private T ComponentOf<T>() where T:Component { return GetComponent<T>() ?? gameObject.AddComponent<T>(); }
        private void Awake()
        {
            BootDebugOverlay.MarkStage("Initializing VR interaction and gameplay systems");
            world=ComponentOf<ApartmentWorld>(); furniture=ComponentOf<FurniturePlacementController>();
            furnitureUse=ComponentOf<FurnitureUse>(); furnitureUse.SetAim(aim); providers=ComponentOf<AIProviderManager>(); ComponentOf<SpeechOutput>();
            companion=ComponentOf<CompanionDirector>(); conversation=ComponentOf<ConversationController>(); voice=ComponentOf<VoiceInput>();
            structure=ComponentOf<StructureEditor>(); ComponentOf<LivingEnvironment>(); menu=ComponentOf<WorldMenu>(); keyboard=ComponentOf<WorldKeyboard>();
            if(rig!=null) { locomotion=rig.GetComponent<QuestLocomotion>() ?? rig.gameObject.AddComponent<QuestLocomotion>(); locomotion.Configure(head,aim); }
            furnitureUse.SetLocomotion(locomotion);
            if (aim != null) aim.gameObject.AddComponent<HandRayVisual>();
            furniture.SetAimOrigin(aim); structure.SetAim(aim); menu.SetAim(aim); keyboard.SetAim(aim);
            menuAction=new InputAction("Open home menu",InputActionType.Button,"<XRController>{LeftHand}/thumbstickClicked");
            menuAction.AddBinding("<Keyboard>/f1"); menuAction.AddBinding("<HandInteraction>{LeftHand}/pointerActivated"); menuAction.Enable();
            SetMode(Mode.Explore);
            BootDebugOverlay.MarkStage("VR scene systems initialized");
        }
        private void Update()
        {
            if(menuAction.WasPressedThisFrame()) { if(menuOpen) CloseMenu(); else MainMenu(); }
            if(status==null && Camera.main!=null)
            {
                var go=new GameObject("Experience Status"); go.transform.SetParent(Camera.main.transform,false);
                go.transform.localPosition=new Vector3(0,.19f,.85f);
                status=go.AddComponent<TextMesh>(); status.fontSize=48; status.characterSize=.004f;
                status.anchor=TextAnchor.MiddleCenter; status.alignment=TextAlignment.Center; status.color=Color.white;
            }
            if(status!=null) status.text=menuOpen?"HOLLOW LIVING": "HOLLOW LIVING | " + mode + " | Menu: left stick click" + (mode==Mode.Explore ? (locomotion!=null && locomotion.IsSeated ? "\nRight grip to stand" : "\nRight grip: doors, seats, objects") : "") +
                (mode==Mode.Build?"\n"+structure.Hint:mode==Mode.Companion?"\n"+voice.State+" | Hold left trigger to talk\n"+conversation.LastReply: "");
        }
        private void OnDestroy() { HideAppearancePreview(false); menuAction?.Dispose(); if(status!=null) Destroy(status.gameObject); }
        private void SetMode(Mode value) { mode=value; ApplyMode(); }
        private void ApplyMode()
        {
            furniture.SetEditing(!menuOpen && mode==Mode.Furniture); furnitureUse.enabled=!menuOpen && mode==Mode.Explore;
            structure.enabled=!menuOpen && mode==Mode.Build;
            voice.enabled=!menuOpen && mode==Mode.Companion;
            if(locomotion!=null) { locomotion.SetEditing(mode!=Mode.Explore); locomotion.enabled=!menuOpen; }
        }
        private void CloseMenu() { HideAppearancePreview(); menuOpen=false; menu.Hide(); keyboard.Hide(); ApplyMode(); }
        private void Choose(Mode value) { if(value!=Mode.Explore && locomotion!=null && locomotion.IsSeated && !locomotion.Stand()) return; mode=value; CloseMenu(); }
        private void Show(string title, params MenuEntry[] entries)
        { menuOpen=true; ApplyMode(); menu.Show(title,new List<MenuEntry>(entries)); }
        private MenuEntry Item(string label, System.Action action) => new MenuEntry(label,action);
        private void MainMenu()
        {
            HideAppearancePreview();
            Show("HOLLOW LIVING",
                Item("Explore",ExploreOptions), Item("Furniture",()=>Choose(Mode.Furniture)),
                Item("Build",()=>Choose(Mode.Build)), Item("Companion",()=>Choose(Mode.Companion)),
                Item("Apartments",Apartments), Item("Appearance",Appearance), Item("Activities",ActivityMenu),
                Item("Voice & AI",VoiceMenu), Item("Memory",MemoryMenu), Item("Lighting",Lighting), Item("Chat",()=>TypeText("",conversation.Submit)));
        }
        private void ExploreOptions()
        {
            Show("Explore",
                Item("Enter apartment",()=>Choose(Mode.Explore)),
                Item("Turn: "+(locomotion!=null && locomotion.SmoothTurn?"Smooth":"Snap"),()=>{
                    if(locomotion!=null) locomotion.SetSmoothTurn(!locomotion.SmoothTurn); ExploreOptions();
                }),
                Item("Teleport: "+(locomotion!=null && locomotion.TeleportEnabled?"ON":"OFF"),()=>{
                    if(locomotion!=null) locomotion.SetTeleport(!locomotion.TeleportEnabled); ExploreOptions();
                }),
                Item("Walk speed",()=>Show("Walk speed",
                    Item("Slower",()=>{if(locomotion!=null) locomotion.SetSpeed(locomotion.Speed-.2f); ExploreOptions();}),
                    Item("Faster",()=>{if(locomotion!=null) locomotion.SetSpeed(locomotion.Speed+.2f); ExploreOptions();}),
                    Item("Back",ExploreOptions))),
                Item("Back",MainMenu));
        }
        private void TypeText(string initial, System.Action<string> submit)
        {
            menu.Hide(); menuOpen=true; ApplyMode();
            keyboard.Show(initial, text=>{submit(text); MainMenu();}, MainMenu);
        }
        private void Apartments()
        {
            Show("Apartments", Item("Save current",()=>{world.SaveCurrent(); Apartments();}),
                Item("New empty",()=>{world.CreateEmpty("New apartment"); CloseMenu();}),
                Item("New furnished",TemplateMenu),
                Item("Load saved",()=>LoadPage(0)), Item("Back",MainMenu));
        }
        private void TemplateMenu()
        {
            var entries=new List<MenuEntry>();
            for(int i=0;i<ApartmentTemplates.Names.Length;i++)
            {
                int style=i; entries.Add(Item(ApartmentTemplates.Names[i],()=>{world.CreateTemplate(style); CloseMenu();}));
            }
            entries.Add(Item("Back",Apartments)); menu.Show("Apartment layouts",entries);
        }
        private void LoadPage(int page)
        {
            string[] ids=world.ListApartments(); var entries=new List<MenuEntry>();
            for(int i=page*6;i<ids.Length && i<page*6+6;i++)
            { string id=ids[i]; string label=world.ApartmentName(id); entries.Add(Item(label.Length>22?label.Substring(0,22):label,()=>ApartmentDetails(id,page))); }
            if((page+1)*6<ids.Length) entries.Add(Item("Next",()=>LoadPage(page+1)));
            if(page>0) entries.Add(Item("Previous",()=>LoadPage(page-1)));
            entries.Add(Item("Back",Apartments)); menu.Show("Saved apartments",entries);
        }
        private void ApartmentDetails(string id, int page)
        {
            Show(world.ApartmentName(id),
                Item("Open",()=>{world.Load(id); CloseMenu();}),
                Item("Rename",()=>TypeText(world.ApartmentName(id),text=>world.RenameApartment(id,text))),
                Item("Delete",()=>Show("Delete saved apartment?",
                    Item("Confirm",()=>{if(world.Current==null || world.Current.id!=id) {world.DeleteApartment(id); LoadPage(0);} else Show("Open another apartment first",Item("Back",()=>ApartmentDetails(id,page)));}),
                    Item("Cancel",()=>ApartmentDetails(id,page)))),
                Item("Back",()=>LoadPage(page)));
        }

        private void ActivityMenu()
        {
            void Request(string activity) { companion.RequestActivity(activity); Choose(Mode.Explore); }
            Show("Companion activities",Item("Walk around",()=>Request("Explore")),
                Item("Sit",()=>Request("Sit")),Item("Read",()=>Request("Read")),
                Item("Look out window",()=>Request("Window")),Item("Kitchen",()=>Request("Kitchen")),
                Item("Watch TV",()=>Request("Watch")),Item("Back",MainMenu));
        }
        private void ShowAppearancePreview()
        {
            if(appearancePreview!=null || Camera.main==null || companion.Appearance==null) return;
            var camera=Camera.main.transform;
            Vector3 forward=camera.forward; forward.y=0;
            if(forward.sqrMagnitude<.01f) forward=Vector3.forward;
            forward.Normalize();
            Vector3 direction=(forward*2.2f+camera.right*1.15f);
            direction.y=0;
            Vector3 pos=camera.position+direction;
            if(Physics.Raycast(camera.position,direction.normalized,out var hit,direction.magnitude))
                pos=hit.point-direction.normalized*.45f;
            pos.y=world.transform.position.y+.02f;
            var root=new GameObject("Appearance preview"); root.transform.position=pos;
            Vector3 facing=camera.position-pos; facing.y=0;
            if(facing.sqrMagnitude>.01f) root.transform.rotation=Quaternion.LookRotation(facing);
            companion.SetPreviewActive(true);
            appearancePreview=root.AddComponent<CompanionAvatar>();
            appearancePreview.Configure(companion.Appearance);
        }
        private void HideAppearancePreview(bool refresh=true)
        {
            if(appearancePreview==null) return;
            appearancePreview.gameObject.SetActive(false); Destroy(appearancePreview.gameObject); appearancePreview=null;
            if(refresh && companion!=null) { companion.RefreshAvatar(); companion.SetPreviewActive(false); }
        }
        private void SaveAvatar()
        {
            companion.SaveAppearance(appearancePreview==null);
            if(appearancePreview!=null) appearancePreview.Configure(companion.Appearance);
        }
        private void Appearance()
        {
            var a=companion.Appearance; if(a==null) return;
            a.EnsureProfiles();
            ShowAppearancePreview();
            Show("Companion appearance",
                Item("Profile: "+(a.feminine?"Woman":"Man"),()=>{a.feminine=!a.feminine; SaveAvatar(); Appearance();}),
                Item("Body proportions",BodyGroups), Item("Wardrobe",Wardrobe),
                Item("Hair style",()=>ChooseAppearance("Hair style",AvatarWardrobe.Hairstyles,()=>a.HairStyle,i=>a.HairStyle=i)),
                Item("Hair color",()=>ChooseAppearance("Hair color",AvatarPalette.HairNames,()=>a.hairColor,i=>a.hairColor=i)),
                Item("Skin tone",()=>ChooseAppearance("Skin tone",AvatarPalette.SkinNames,()=>a.skinColor,i=>a.skinColor=i)),
                Item("Eye color",()=>ChooseAppearance("Eye color",AvatarPalette.EyeNames,()=>a.eyeColor,i=>a.eyeColor=i)),
                Item("Voice & language",VoiceAppearance), Item("Back",MainMenu));
        }
        private void ChooseAppearance(string title,string[] names,System.Func<int> read,System.Action<int> write)
        {
            ChoicePage(title,names,read,write,0,Appearance);
        }
        private void ChoicePage(string title,string[] names,System.Func<int> read,System.Action<int> write,int page,System.Action back)
        {
            var entries=new List<MenuEntry>();
            for(int i=page*6;i<names.Length && i<page*6+6;i++)
            {
                int index=i;
                entries.Add(Item((read()==index?"* ":"")+names[index],()=>{
                    write(index); SaveAvatar(); ChoicePage(title,names,read,write,page,back);
                }));
            }
            if(page>0) entries.Add(Item("Previous",()=>ChoicePage(title,names,read,write,page-1,back)));
            if((page+1)*6<names.Length) entries.Add(Item("Next",()=>ChoicePage(title,names,read,write,page+1,back)));
            entries.Add(Item("Back",back)); menu.Show(title,entries);
        }
        private void BodyGroups()
        {
            var entries=new List<MenuEntry>();
            for(int i=0;i<BodyParameters.Groups.Length;i++)
            { int group=i; entries.Add(Item(BodyParameters.Groups[i],()=>BodyGroup(group,0))); }
            entries.Add(Item("Reset profile",()=>Show("Reset this body?",
                Item("Confirm",()=>{
                    var a=companion.Appearance;
                    if(a.feminine) a.femaleBody=BodyShape.Default(true); else a.maleBody=BodyShape.Default(false);
                    SaveAvatar(); BodyGroups();
                }),Item("Cancel",BodyGroups))));
            entries.Add(Item("Back",Appearance)); menu.Show("Body proportions",entries);
        }
        private void BodyGroup(int group,int page)
        {
            var parameters=BodyParameters.All[group]; var entries=new List<MenuEntry>();
            for(int i=page*6;i<parameters.Length && i<page*6+6;i++)
            {
                int index=i; var p=parameters[i];
                entries.Add(Item(p.Name+" "+Mathf.RoundToInt(p.Read(companion.Appearance.Body)*100),
                    ()=>BodyValue(group,index,page)));
            }
            if(page>0) entries.Add(Item("Previous",()=>BodyGroup(group,page-1)));
            if((page+1)*6<parameters.Length) entries.Add(Item("Next",()=>BodyGroup(group,page+1)));
            entries.Add(Item("Back",BodyGroups)); menu.Show(BodyParameters.Groups[group],entries);
        }
        private void BodyValue(int group,int index,int page)
        {
            var p=BodyParameters.All[group][index]; var body=companion.Appearance.Body;
            System.Action<float> change=v=>{
                p.Write(body,Mathf.Clamp01(v)); SaveAvatar(); BodyValue(group,index,page);
            };
            Show(p.Name+" "+Mathf.RoundToInt(p.Read(body)*100),
                Item("- 10",()=>change(p.Read(body)-.10f)), Item("- 2",()=>change(p.Read(body)-.02f)),
                Item("+ 2",()=>change(p.Read(body)+.02f)), Item("+ 10",()=>change(p.Read(body)+.10f)),
                Item("Center",()=>change(.5f)),
                Item("Back",()=>BodyGroup(group,page)));
        }
        private void Wardrobe()
        {
            var w=companion.Appearance.Clothes;
            Show("Wardrobe",
                Item("Top: "+Name(AvatarWardrobe.Tops,w.top),()=>WardrobeChoice("Top",AvatarWardrobe.Tops,()=>w.top,i=>w.top=i)),
                Item("Bottom: "+Name(AvatarWardrobe.Bottoms,w.bottom),()=>WardrobeChoice("Bottom",AvatarWardrobe.Bottoms,()=>w.bottom,i=>w.bottom=i)),
                Item("Layer: "+Name(AvatarWardrobe.Layers,w.outer),()=>WardrobeChoice("Layer",AvatarWardrobe.Layers,()=>w.outer,i=>w.outer=i)),
                Item("Shoes: "+Name(AvatarWardrobe.Shoes,w.shoes),()=>WardrobeChoice("Shoes",AvatarWardrobe.Shoes,()=>w.shoes,i=>w.shoes=i)),
                Item("Headwear: "+Name(AvatarWardrobe.Headwear,w.headwear),()=>WardrobeChoice("Headwear",AvatarWardrobe.Headwear,()=>w.headwear,i=>w.headwear=i)),
                Item("Accessory: "+Name(AvatarWardrobe.Accessories,w.accessory),()=>WardrobeChoice("Accessory",AvatarWardrobe.Accessories,()=>w.accessory,i=>w.accessory=i)),
                Item("Colors",ClothingColors),Item("Back",Appearance));
        }
        private static string Name(string[] names,int index) => names[AvatarPalette.Index(index,names.Length)];
        private void WardrobeChoice(string title,string[] names,System.Func<int> read,System.Action<int> write)
            =>ChoicePage(title,names,read,write,0,Wardrobe);
        private void ClothingColors()
        {
            var w=companion.Appearance.Clothes;
            Show("Clothing colors",
                Item("Top: "+Name(AvatarPalette.FabricNames,w.topColor),()=>WardrobeChoice("Top color",AvatarPalette.FabricNames,()=>w.topColor,i=>w.topColor=i)),
                Item("Bottom: "+Name(AvatarPalette.FabricNames,w.bottomColor),()=>WardrobeChoice("Bottom color",AvatarPalette.FabricNames,()=>w.bottomColor,i=>w.bottomColor=i)),
                Item("Layer: "+Name(AvatarPalette.FabricNames,w.outerColor),()=>WardrobeChoice("Layer color",AvatarPalette.FabricNames,()=>w.outerColor,i=>w.outerColor=i)),
                Item("Shoes: "+Name(AvatarPalette.FabricNames,w.shoeColor),()=>WardrobeChoice("Shoe color",AvatarPalette.FabricNames,()=>w.shoeColor,i=>w.shoeColor=i)),
                Item("Hat: "+Name(AvatarPalette.FabricNames,w.headwearColor),()=>WardrobeChoice("Headwear color",AvatarPalette.FabricNames,()=>w.headwearColor,i=>w.headwearColor=i)),
                Item("Accent: "+Name(AvatarPalette.FabricNames,w.accessoryColor),()=>WardrobeChoice("Accent color",AvatarPalette.FabricNames,()=>w.accessoryColor,i=>w.accessoryColor=i)),
                Item("Back",Wardrobe));
        }
        private void VoiceAppearance()
        {
            var a=companion.Appearance;
            Show("Voice & language",
                Item("Arabic",()=>{a.language="ar-SA"; SaveAvatar(); VoiceAppearance();}),
                Item("English",()=>{a.language="en-US"; SaveAvatar(); VoiceAppearance();}),
                Item("Next device voice",()=>{
                    var voices=GetComponent<SpeechOutput>().Voices(a.language);
                    if(voices.Length>0) a.voiceName=voices[(System.Array.IndexOf(voices,a.voiceName)+1)%voices.Length];
                    SaveAvatar(); VoiceAppearance();
                }),
                Item("Volume",()=>{a.voiceVolume=a.voiceVolume<=.1f?1f:Mathf.Max(0,a.voiceVolume-.2f); SaveAvatar(); VoiceAppearance();}),
                Item("Name",()=>TypeText(a.name,t=>{if(!string.IsNullOrWhiteSpace(t)) {a.name=t; SaveAvatar();}})),
                Item("Personality",()=>TypeText(a.personality,t=>{if(!string.IsNullOrWhiteSpace(t)) {a.personality=t; SaveAvatar();}})),
                Item("Back",Appearance));
        }
        private void VoiceMenu()
        {
            Show("Voice & AI", Item("Provider: "+providers.ActiveLabel,()=>{providers.Next(); VoiceMenu();}),
                Item("Remote data: "+(providers.Preferences.allowRemote?"ON":"OFF"),()=>{if(providers.Preferences.allowRemote) {providers.SetRemoteConsent(false); VoiceMenu();} else Show("Send chats to selected backend?",Item("Allow",()=>{providers.SetRemoteConsent(true); VoiceMenu();}),Item("Cancel",VoiceMenu));}),
                Item("Mic upload: "+(voice.Consent?"ON":"OFF"),()=>{if(voice.Consent) {voice.SetConsent(false); VoiceMenu();} else Show("Upload microphone audio?",Item("Allow",()=>{voice.SetConsent(true); VoiceMenu();}),Item("Cancel",VoiceMenu));}),
                Item("Speech: "+(conversation.SpeakEnabled?"ON":"OFF"),()=>{conversation.SpeakEnabled=!conversation.SpeakEnabled; VoiceMenu();}),
                Item("Test: "+providers.ConnectionStatus,()=>{providers.TestConnection(); VoiceMenu();}),
                Item("Refresh status",VoiceMenu),
                Item("Back",MainMenu));
        }
        private void MemoryMenu()
        {
            Show("Memory",Item("Memory: "+(conversation.Memory.Data.enabled?"ON":"OFF"),()=>{conversation.Memory.Enable(!conversation.Memory.Data.enabled); MemoryMenu();}),
                Item("View",()=>MemoryPage(0)),Item("Add",()=>TypeText("",text=>{conversation.Submit("remember "+text);})),Item("Reset",()=>Show("Erase all memories?",Item("Confirm",()=>{conversation.Memory.Reset(); MemoryMenu();}),Item("Cancel",MemoryMenu))),Item("Back",MainMenu));
        }
        private void MemoryPage(int page)
        {
            var items=conversation.Memory.Data.items; var entries=new List<MenuEntry>();
            for(int i=page*6;i<items.Count && i<page*6+6;i++)
            { var item=items[i]; entries.Add(Item((i+1)+". "+(item.text.Length>18?item.text.Substring(0,18)+"…":item.text),()=>Show(item.text,Item("Edit",()=>TypeText(item.text,text=>{conversation.Memory.Edit(item.id,text);})),Item("Delete",()=>{conversation.Memory.Delete(item.id); MemoryPage(0);}),Item("Back",()=>MemoryPage(page))))); }
            if((page+1)*6<items.Count) entries.Add(Item("Next",()=>MemoryPage(page+1)));
            if(page>0) entries.Add(Item("Previous",()=>MemoryPage(page-1)));
            entries.Add(Item("Back",MemoryMenu)); menu.Show("Saved memories",entries);
        }
        private void Lighting()
        {
            Show("Lighting & view",Item("Brighter",()=>{world.Current.lightIntensity=Mathf.Clamp(world.Current.lightIntensity+.2f,.2f,2); world.ReplacePlan(world.Current); Lighting();}),
                Item("Dimmer",()=>{world.Current.lightIntensity=Mathf.Clamp(world.Current.lightIntensity-.2f,.2f,2); world.ReplacePlan(world.Current); Lighting();}),
                Item("Time of day",()=>{world.Current.viewStyle=(world.Current.viewStyle+1)%3; world.ReplacePlan(world.Current); Lighting();}),
                Item("Location",()=>{world.Current.locationStyle=(world.Current.locationStyle+1)%3; world.ReplacePlan(world.Current); Lighting();}),
                Item("Floor: "+(world.Current.floorStyle==0?"Wood":world.Current.floorStyle==1?"Tile":"Plain"),()=>{world.Current.floorStyle=(world.Current.floorStyle+1)%3; world.ReplacePlan(world.Current); Lighting();}),Item("Back",MainMenu));
        }
    }
}


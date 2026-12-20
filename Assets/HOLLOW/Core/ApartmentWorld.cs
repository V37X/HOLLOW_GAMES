using System;
using System.Collections;
using System.IO;
using HollowLiving.Diagnostics;
using HollowLiving.Builder;
using HollowLiving.Living;
using HollowLiving.SaveSystem;
using UnityEngine;

namespace HollowLiving.Core
{
    [RequireComponent(typeof(ApartmentBuilder))]
    public sealed class ApartmentWorld : MonoBehaviour
    {
        [SerializeField] private Material floorMaterial;
        [SerializeField] private Material wallMaterial;
        [SerializeField] private bool createStarterOnStart = true;
        private ApartmentBuilder builder;
        private ApartmentStore store;
        public ApartmentPlan Current { get; private set; }
        public event Action PlanChanged;

        private void Awake()
        {
            builder = GetComponent<ApartmentBuilder>();
            store = new ApartmentStore(Path.Combine(Application.persistentDataPath, "apartments"));
        }

        private IEnumerator Start()
        {
            if (!createStarterOnStart || Current != null) yield break;
            yield return null;
            BootDebugOverlay.MarkStage("Loading saved apartment");
            string lastId = PlayerPrefs.GetString("HollowLiving.LastApartment", "");
            bool loaded = false;
            if (!string.IsNullOrEmpty(lastId))
            {
                try
                {
                    Load(lastId);
                    loaded = true;
                }
                catch (Exception e) { Debug.LogException(e, this); }
            }
            if (loaded)
            {
                BootDebugOverlay.MarkStage("Saved apartment loaded");
                yield break;
            }
            try
            {
                BootDebugOverlay.MarkStage("Creating starter apartment");
                CreateStarter("Hollow Living");
                BootDebugOverlay.MarkStage("Apartment ready");
            }
            catch (Exception e) { Debug.LogException(e, this); }
        }

        public void CreateStarter(string displayName)
        {
            Current = StarterApartment.Create(displayName);
            Rebuild();
        }

        public void CreateTemplate(int style)
        {
            style=Mathf.Clamp(style,0,ApartmentTemplates.Names.Length-1);
            Current=ApartmentTemplates.Create(style,ApartmentTemplates.Names[style]);
            Rebuild();
        }

        public void CreateEmpty(string name)
        {
            Current = new ApartmentPlan { id = Guid.NewGuid().ToString("N"), displayName = name }; Rebuild();
        }
        public string[] ListApartments() => store.ListIds();
        public string ApartmentName(string id)
        {
            try { return store.Load(id).displayName ?? "Apartment"; }
            catch (Exception) { return "Unreadable apartment"; }
        }
        public void RenameApartment(string id, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var plan = store.Load(id); plan.displayName = name.Trim(); store.Save(plan);
            if (Current != null && Current.id == id) Current.displayName = plan.displayName;
        }
        public void DeleteApartment(string id)
        {
            if (Current != null && Current.id == id) throw new InvalidOperationException("Open another apartment before deleting this one.");
            store.Delete(id);
            if (PlayerPrefs.GetString("HollowLiving.LastApartment", "") == id) PlayerPrefs.DeleteKey("HollowLiving.LastApartment");
        }

        public FurniturePlacement AddFurniture(string catalogId, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (Current == null) throw new InvalidOperationException("No apartment is open.");
            var placement = new FurniturePlacement { id = Guid.NewGuid().ToString("N"), catalogId = catalogId,
                position = position, rotation = rotation, scale = scale };
            Current.furniture.Add(placement);
            PlanChanged?.Invoke();
            return placement;
        }

        public void UpdateFurniture(FurniturePlacement placement)
        {
            if (Current == null || !Current.furniture.Contains(placement)) return;
            PlanChanged?.Invoke();
        }

        public void RemoveFurniture(FurniturePlacement placement)
        {
            if (Current != null && Current.furniture.Remove(placement)) PlanChanged?.Invoke();
        }

        public void SaveCurrent()
        {
            if (Current == null) throw new InvalidOperationException("No apartment is open.");
            store.Save(Current);
            PlayerPrefs.SetString("HollowLiving.LastApartment", Current.id);
            PlayerPrefs.Save();
        }

        public void Load(string id)
        {
            Current = store.Load(id);
            if (Current.furniture == null) Current.furniture = new System.Collections.Generic.List<FurniturePlacement>();
            Rebuild();
        }

        public void ReplacePlan(ApartmentPlan plan)
        {
            Current = plan ?? throw new ArgumentNullException(nameof(plan));
            Rebuild();
        }

        private void Rebuild()
        {
            builder.Build(Current, floorMaterial, wallMaterial);
            PlanChanged?.Invoke();
        }
    }
}




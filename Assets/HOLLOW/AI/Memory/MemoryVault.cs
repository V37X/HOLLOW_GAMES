using System;
using System.Collections.Generic;
using HollowLiving.SaveSystem;
using UnityEngine;

namespace HollowLiving.AI.Memory
{
    [Serializable] public sealed class MemoryItem { public string id, text; }
    [Serializable] public sealed class MemoryData
    {
        public bool enabled;
        public List<MemoryItem> items = new List<MemoryItem>();
    }
    public sealed class MemoryVault
    {
        public MemoryData Data { get; private set; }
        public MemoryVault()
        {
            Data = new MemoryData();
        }
        public void Load()
        {
            Data = LocalJsonStore.Read("memories.json", () => new MemoryData());
            if (Data.items == null) Data.items = new List<MemoryItem>();
        }
        public void Enable(bool enabled) { Data.enabled = enabled; Save(); }
        public bool Remember(string text)
        {
            if (!Data.enabled || string.IsNullOrWhiteSpace(text)) return false;
            Data.items.Add(new MemoryItem { id = Guid.NewGuid().ToString("N"), text = text.Trim() }); Save(); return true;
        }
        public bool Edit(string id, string text)
        {
            var item = Find(id); if (item == null || string.IsNullOrWhiteSpace(text)) return false;
            item.text = text.Trim(); Save(); return true;
        }
        public bool Delete(string id) { var item = Find(id); if (item == null) return false; Data.items.Remove(item); Save(); return true; }
        public void Reset() { Data.items.Clear(); Save(); }
        private MemoryItem Find(string id) => Data.items.Find(x => x != null && x.id == id);
        private void Save() => LocalJsonStore.Write("memories.json", Data, false);
        public string[] Context()
        {
            if (!Data.enabled) return Array.Empty<string>();
            var result = new List<string>();
            foreach (var item in Data.items) if (item != null) result.Add(item.text);
            return result.ToArray();
        }
    }
}

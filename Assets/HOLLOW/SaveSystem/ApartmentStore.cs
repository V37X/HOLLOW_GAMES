using System;
using System.IO;
using HollowLiving.Living;
using UnityEngine;

namespace HollowLiving.SaveSystem
{
    public sealed class ApartmentStore
    {
        private readonly string directory;

        public ApartmentStore(string directory)
        {
            this.directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        public void Save(ApartmentPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            string path = PathFor(plan.id);
            Directory.CreateDirectory(directory);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(plan, true));
            if (File.Exists(path))
            {
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
            }
            File.Move(temp, path);
        }

        public ApartmentPlan Load(string id)
        {
            var plan = JsonUtility.FromJson<ApartmentPlan>(File.ReadAllText(PathFor(id)));
            if (plan == null || plan.schemaVersion != 1 || plan.id != id)
                throw new InvalidDataException("Unsupported or invalid apartment save.");
            return plan;
        }

        public void Delete(string id)
        {
            string path = PathFor(id);
            foreach (string file in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(file)) File.Delete(file);
        }

        public string[] ListIds()
        {
            if (!Directory.Exists(directory)) return Array.Empty<string>();
            return Array.ConvertAll(Directory.GetFiles(directory, "*.json"), Path.GetFileNameWithoutExtension);
        }

        private string PathFor(string id)
        {
            if (!Guid.TryParseExact(id, "N", out _)) throw new ArgumentException("Invalid apartment ID.", nameof(id));
            return Path.Combine(directory, id + ".json");
        }
    }
}


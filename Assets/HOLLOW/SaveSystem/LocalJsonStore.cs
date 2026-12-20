using System;
using System.IO;
using UnityEngine;

namespace HollowLiving.SaveSystem
{
    public static class LocalJsonStore
    {
        public static T Read<T>(string file, Func<T> create) where T : class
        {
            string path = Path.Combine(Application.persistentDataPath, file);
            if (!File.Exists(path)) return create();
            try { return JsonUtility.FromJson<T>(File.ReadAllText(path)) ?? create(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                return create();
            }
        }

        public static void Write<T>(string file, T value, bool keepBackup = true) where T : class
        {
            string path = Path.Combine(Application.persistentDataPath, file);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(value, true));
            if (!keepBackup && File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (File.Exists(path))
            {
                if (keepBackup) File.Copy(path, path + ".bak", true);
                File.Delete(path);
            }
            File.Move(temp, path);
        }
    }
}
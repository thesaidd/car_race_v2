using System;
using System.IO;
using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>JSON profile in persistentDataPath. Writes go to a temporary file first and the previous save is kept as a backup.</summary>
    public static class SaveSystem
    {
        /// <summary>Automated tests point this somewhere else so they never touch the player's own save.</summary>
        public static string Folder;
        public static string FilePath => Path.Combine(Folder ?? Application.persistentDataPath, "profile.json");

        public static Profile Load() => Load(FilePath);
        public static bool Save(Profile p) => Save(p, FilePath);

        public static Profile Load(string path)
        {
            foreach (var f in new[] { path, path + ".bak" })
            {
                try
                {
                    if (!File.Exists(f)) continue;
                    var p = JsonUtility.FromJson<Profile>(File.ReadAllText(f));
                    if (p == null) continue;
                    p.Sanitize();
                    return p;
                }
                catch (Exception e) { Debug.LogWarning($"Gece Hattı: could not read save '{Path.GetFileName(f)}': {e.Message}"); }
            }
            return Profile.Fresh();
        }

        public static bool Save(Profile p, string path)
        {
            try
            {
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(p, true));
                if (File.Exists(path)) { File.Copy(path, path + ".bak", true); File.Delete(path); }
                File.Move(tmp, path);
                return true;
            }
            catch (Exception e) { Debug.LogError($"Gece Hattı: saving failed: {e.Message}"); return false; }
        }
    }
}

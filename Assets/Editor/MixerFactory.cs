using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace GeceHatti.EditorTools
{
    /// <summary>
    /// Unity has no public API to create an AudioMixer, so this calls the editor's own class by reflection.
    /// If a Unity update changes it, the game still works: buses fall back to volume scaling in AudioHub.
    /// </summary>
    internal static class MixerFactory
    {
        public static void Build(GameAssets a)
        {
            const string path = Ed.Generated + "/Audio/GeceHatti.mixer"; string[] names = { "Engine", "Effects", "Ambience", "Ui" };
            try
            {
                var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
                if (mixer == null)
                {
                    Ed.Folder(Ed.Generated + "/Audio"); const BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static; var type = typeof(AssetDatabase).Assembly.GetType("UnityEditor.Audio.AudioMixerController", true); var c = type.GetMethod("CreateMixerControllerAtPath", f).Invoke(null, new object[] { path }); var master = type.GetProperty("masterGroup", f).GetValue(c);
                    foreach (var n in names) { var g = type.GetMethod("CreateNewGroup", f).Invoke(c, new object[] { n, false }); type.GetMethod("AddChildToParent", f).Invoke(c, new[] { g, master }); }
                    EditorUtility.SetDirty((UnityEngine.Object)c); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(path); mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
                }
                AudioMixerGroup Group(string n) { foreach (var g in mixer.FindMatchingGroups(n)) if (g.name == n) return g; return null; }
                a.mixEngine = Group("Engine"); a.mixEffects = Group("Effects"); a.mixAmbience = Group("Ambience"); a.mixUi = Group("Ui");
            }
            catch (Exception e) { Debug.LogWarning("Gece Hattı: the audio mixer could not be created (" + (e.InnerException ?? e).Message + "). Volume settings still work."); }
        }
    }
}

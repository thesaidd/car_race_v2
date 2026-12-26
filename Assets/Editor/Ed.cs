using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GeceHatti.EditorTools
{
    /// <summary>Paths and small asset helpers shared by the builders.</summary>
    internal static class Ed
    {
        public const string Generated = "Assets/Generated", Art = "Assets/Art", Scenes = "Assets/Scenes";

        public static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return; string parent = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Keeps an existing asset (and its GUID) so references survive a rebuild.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a != null) return a; Folder(Path.GetDirectoryName(path).Replace('\\', '/')); a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); return a;
        }

        public static T[] All<T>(string folder, string filter) where T : Object
        {
            var list = new List<T>(); if (AssetDatabase.IsValidFolder(folder)) foreach (var g in AssetDatabase.FindAssets(filter, new[] { folder })) { var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)); if (a != null) list.Add(a); }
            list.Sort((x, y) => string.CompareOrdinal(x.name, y.name)); return list.ToArray();
        }

        public static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/Textures/{name}.png");

        /// <summary>Opens a project settings object for editing through Unity's own serializer.</summary>
        public static SerializedObject Settings(string type, string file)
        {
            // On a first open the file may not be on disk yet, so ask the editor for the live object before looking at the path.
            Object o = Unsupported.GetSerializedAssetInterfaceSingleton(type);
            if (o == null) foreach (var a in AssetDatabase.LoadAllAssetsAtPath($"ProjectSettings/{file}.asset")) if (a != null) { o = a; break; }
            if (o == null) throw new System.InvalidOperationException($"ProjectSettings/{file}.asset could not be opened.");
            return new SerializedObject(o);
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace GeceHatti.EditorTools
{
    /// <summary>Import presets by folder and file name, so replacing an art file never needs manual settings.</summary>
    internal sealed class ImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 3;
        private bool Mine => assetPath.StartsWith(Ed.Art + "/");
        private bool In(string folder) => assetPath.StartsWith($"{Ed.Art}/{folder}/");

        private void OnPreprocessTexture()
        {
            if (!In("Textures")) return; var t = (TextureImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool normal = n.EndsWith("Normal"), data = n.EndsWith("_Mask") || In("Textures/Masks"), ui = In("Textures/UI"), card = In("Textures/Signs") || In("Textures/Effects") || In("Textures/Dashboard");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = !normal && !data; t.mipmapEnabled = !ui; t.streamingMipmaps = !ui && !card; t.alphaIsTransparency = !data && !normal && (card || ui); t.wrapMode = card || ui ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (n == "Streak" || n == "GlassDrops" || n == "SkidMark") t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = In("Textures/Surfaces") ? 8 : card ? 4 : 2; t.maxTextureSize = 2048; t.npotScale = ui || card ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
            t.textureCompression = ui || In("Textures/Dashboard") ? TextureImporterCompression.Uncompressed : normal || data ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        }

        private void OnPreprocessModel()
        {
            if (!In("Models")) return; var m = (ModelImporter)assetImporter; m.globalScale = 1f; m.useFileScale = true; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importCameras = m.importLights = m.importBlendShapes = m.importVisibility = false; m.preserveHierarchy = true; m.addCollider = false; m.isReadable = false;
            m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.meshCompression = ModelImporterMeshCompression.Off; m.generateSecondaryUV = false;
            // Imported materials only carry the slot names; the prefab builder swaps in the HDRP library by name.
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; m.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        private void OnPreprocessAudio()
        {
            if (!In("Audio")) return; var a = (AudioImporter)assetImporter; bool bed = In("Audio/Ambience"), ui = In("Audio/UI"); a.forceToMono = !bed && !ui; a.loadInBackground = bed; var s = a.defaultSampleSettings;
            s.loadType = bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = bed ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = 0.75f; s.preloadAudioData = true; a.defaultSampleSettings = s;
        }
    }
}

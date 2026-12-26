using System.Collections.Generic;
using System.Text;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti
{
    /// <summary>Checks at start-up that the systems the game relies on are really there. One log line, plus details for problems.</summary>
    public static class SelfCheck
    {
        public struct Item { public string name; public bool ok, required; }

        public static List<Item> Run()
        {
            var a = GameAssets.Instance; var list = new List<Item>();
            void Add(string n, bool ok, bool required) => list.Add(new Item { name = n, ok = ok, required = required });
            Add("HDRP active", GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset, true);
            // An assigned asset proves nothing: when HDRP fails to start there is no pipeline and the screen stays black.
            if (Application.isPlaying) Add("HDRP running", RenderPipelineManager.currentPipeline is HDRenderPipeline, true);
            Add("Linear colour space", QualitySettings.activeColorSpace == ColorSpace.Linear, true);
            Add("Four quality levels", QualitySettings.names.Length >= 4, false); Add("Input actions", a.input != null, false); Add("UI panel", a.panel != null, true);
            foreach (var c in CarCatalog.Playable) Add("Model " + c.displayName, a.Car(c.id) != null, false);
            Add("Police and traffic models", a.Car("polis") != null && a.Car("sehir_sedan") != null && a.Car("kargo_van") != null, false); Add("Cockpit model", a.cockpit != null, false);
            Add("Effect shader", a.effectShader != null && a.effectShader.isSupported, false); Add("Audio clips", a.clips.Length >= 30, false);
            Add("Scenes in build list", Application.CanStreamedLevelBeLoaded(GameRoot.City) && Application.CanStreamedLevelBeLoaded(GameRoot.Garage), true); Add("City data", CityPlan.Shared.Track.Length > 1000f, true);
            return list;
        }

        public static string Report(List<Item> items)
        {
            int bad = 0; var sb = new StringBuilder(); foreach (var i in items) if (!i.ok) { bad++; sb.Append(sb.Length > 0 ? ", " : "").Append(i.name).Append(i.required ? " (required)" : " (placeholder in use)"); }
            return bad == 0 ? $"Gece Hattı self-check: all {items.Count} checks passed." : $"Gece Hattı self-check: {bad} of {items.Count} need attention: {sb}.";
        }
    }
}

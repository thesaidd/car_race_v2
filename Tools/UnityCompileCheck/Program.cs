// Compiles the project the way Unity does, against Unity's own published C# sources and without the Unity editor.
//
//   UnityCompileCheck <project root> <reference dir> <netstandard2.1 ref dir> <package root> [<package root> ...]
//
//   reference dir   built UnityCsReference (UnityEngine.dll and UnityEditor.dll in Projects/CSharp/bin/Release/netstandard2.1)
//   package root    folder with a package.json, or a folder of such folders. Later roots never replace earlier ones.
//
// Every .asmdef becomes its own assembly and gets only the references, precompiled dlls, defines and platforms it declares.
// A reference that is missing from an .asmdef is therefore an error here, exactly as it is in the editor.
// Packages Unity does not publish as source (Burst, Collections, uGUI, Timeline, Test Framework) are replaced by generated stubs.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.Json; using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax; using System.Threading.Tasks;

sealed class Asm
{
    public string Name, Dir, File; public bool Project, Unsafe, Override, NoEngine; public List<string> Refs = new(), Include = new(), Exclude = new(), Precompiled = new(), Constraints = new(); public List<(string name, string expr, string define)> Versions = new(); public List<string> Sources = new();
    public bool EditorOnly => Include.Count == 1 && Include[0] == "Editor";
    public bool InPlayer => Include.Count > 0 ? Include.Contains("WindowsStandalone64") : !Exclude.Contains("WindowsStandalone64");
    public bool InEditor => Include.Count > 0 ? Include.Contains("Editor") : !Exclude.Contains("Editor");
}

static class P
{
    static readonly string[] Engine = { "UNITY_6000", "UNITY_6000_3", "UNITY_6000_3_31", "UNITY_5_3_OR_NEWER", "UNITY_2017_1_OR_NEWER", "UNITY_2018_1_OR_NEWER", "UNITY_2019_1_OR_NEWER", "UNITY_2019_3_OR_NEWER", "UNITY_2019_4_OR_NEWER", "UNITY_2020_1_OR_NEWER", "UNITY_2020_2_OR_NEWER", "UNITY_2020_3_OR_NEWER", "UNITY_2021_1_OR_NEWER", "UNITY_2021_2_OR_NEWER", "UNITY_2021_3_OR_NEWER", "UNITY_2022_1_OR_NEWER", "UNITY_2022_2_OR_NEWER", "UNITY_2022_3_OR_NEWER", "UNITY_2023_1_OR_NEWER", "UNITY_2023_2_OR_NEWER", "UNITY_2023_3_OR_NEWER", "UNITY_6000_0_OR_NEWER", "UNITY_6000_1_OR_NEWER", "UNITY_6000_2_OR_NEWER", "UNITY_6000_3_OR_NEWER", "UNITY_64", "UNITY_STANDALONE", "UNITY_STANDALONE_WIN", "ENABLE_INPUT_SYSTEM", "ENABLE_AUDIO", "ENABLE_PHYSICS", "ENABLE_UNITYWEBREQUEST", "ENABLE_VIDEO", "ENABLE_VIRTUALTEXTURING", "NET_STANDARD_2_1", "NET_STANDARD", "NET_STANDARD_2_0", "CSHARP_7_3_OR_NEWER", "UNITY_ASSERTIONS" };
    static readonly Dictionary<string, Asm> All = new(); static readonly Dictionary<string, string> Guids = new(), Installed = new(); static readonly List<MetadataReference> Bcl = new(); static MetadataReference UE, UEd; static string RefDir;

    // ------------------------------------------------ asmdef and package discovery

    static List<string> Strings(JsonElement e, string n) => e.TryGetProperty(n, out var a) && a.ValueKind == JsonValueKind.Array ? a.EnumerateArray().Select(x => x.GetString()).ToList() : new List<string>();
    static bool Flag(JsonElement e, string n) => e.TryGetProperty(n, out var a) && a.ValueKind == JsonValueKind.True;
    static bool Hidden(string dir) { string n = Path.GetFileName(dir); return n.StartsWith(".") || n.EndsWith("~"); }

    static void Discover(string root, bool project)
    {
        var owner = new Dictionary<string, Asm>(); var loose = new List<string>();
        void Walk(string dir, Asm current)
        {
            foreach (var f in Directory.GetFiles(dir, "*.asmdef"))
            {
                var e = JsonDocument.Parse(File.ReadAllText(f), new JsonDocumentOptions { AllowTrailingCommas = true }).RootElement;
                var a = new Asm { Name = e.GetProperty("name").GetString(), Dir = dir, File = f, Project = project, Refs = Strings(e, "references"), Include = Strings(e, "includePlatforms"), Exclude = Strings(e, "excludePlatforms"), Precompiled = Strings(e, "precompiledReferences"), Constraints = Strings(e, "defineConstraints"), Unsafe = Flag(e, "allowUnsafeCode"), Override = Flag(e, "overrideReferences"), NoEngine = Flag(e, "noEngineReferences") };
                if (e.TryGetProperty("versionDefines", out var v)) foreach (var x in v.EnumerateArray()) a.Versions.Add((x.GetProperty("name").GetString(), x.GetProperty("expression").GetString(), x.GetProperty("define").GetString()));
                if (File.Exists(f + ".meta")) { var m = Regex.Match(File.ReadAllText(f + ".meta"), @"guid: (\w+)"); if (m.Success) Guids[m.Groups[1].Value] = a.Name; }
                if (All.ContainsKey(a.Name)) { if (project) Problem($"two assembly definitions are called {a.Name}"); a = All[a.Name]; } else All[a.Name] = a; current = a;
            }
            foreach (var f in Directory.GetFiles(dir, "*.asmref")) { string r = JsonDocument.Parse(File.ReadAllText(f)).RootElement.GetProperty("reference").GetString(); r = r.StartsWith("GUID:") && Guids.TryGetValue(r[5..], out var g) ? g : r; if (All.TryGetValue(r, out var t)) current = t; else current = new Asm(); }
            foreach (var f in Directory.GetFiles(dir, "*.cs")) if (!Path.GetFileName(f).StartsWith(".")) if (current != null) current.Sources.Add(f); else loose.Add(f);
            foreach (var d in Directory.GetDirectories(dir)) if (!Hidden(d)) Walk(d, current);
        }
        Walk(root, null); if (project) foreach (var f in loose) Problem($"{f} is in no assembly definition and would land in Assembly-CSharp");
    }

    static readonly SortedSet<string> Problems = new(StringComparer.Ordinal); static void Problem(string s) { lock (Problems) Problems.Add(s); }

    static int[] Ver(string s) => Regex.Match(s ?? "", @"^\d+(\.\d+)*").Value.Split('.').Select(x => int.TryParse(x, out int i) ? i : 0).Concat(new[] { 0, 0, 0 }).Take(3).ToArray();
    static int Cmp(string a, string b) { int[] x = Ver(a), y = Ver(b); for (int i = 0; i < 3; i++) if (x[i] != y[i]) return x[i].CompareTo(y[i]); return 0; }
    static bool Matches(string version, string expr)
    {
        expr = (expr ?? "").Trim(); if (expr == "") return true; if (!expr.StartsWith("[") && !expr.StartsWith("(")) return Cmp(version, expr) >= 0; string body = expr[1..^1]; if (!body.Contains(',')) return Cmp(version, body) == 0; var p = body.Split(','); bool lo = p[0].Trim() == "" || (expr[0] == '[' ? Cmp(version, p[0]) >= 0 : Cmp(version, p[0]) > 0), hi = p[1].Trim() == "" || (expr[^1] == ']' ? Cmp(version, p[1]) <= 0 : Cmp(version, p[1]) < 0); return lo && hi;
    }

    static HashSet<string> Defines(Asm a, bool editor)
    {
        var d = new HashSet<string>(Engine); if (editor) { d.Add("UNITY_EDITOR"); d.Add("UNITY_EDITOR_64"); d.Add("UNITY_EDITOR_WIN"); d.Add("UNITY_INCLUDE_TESTS"); }
        foreach (var v in a.Versions) if (v.name == "Unity" ? Matches("6000.3.31", v.expr) : Installed.TryGetValue(v.name, out var have) && Matches(have, v.expr)) d.Add(v.define); return d;
    }

    static bool Constrained(Asm a, HashSet<string> d) => a.Constraints.All(c => c.Split("||").Any(x => { x = x.Trim(); return x.StartsWith("!") ? !d.Contains(x[1..]) : d.Contains(x); }));
    static string Resolve(string r) => r.StartsWith("GUID:") ? Guids.TryGetValue(r[5..], out var n) ? n : r : r;

    // ------------------------------------------------ stubs for packages without published source

    /// <summary>Collects type names a set of assemblies cannot resolve and gives them an assembly, so signatures keep pointing at the right place.</summary>
    static readonly Dictionary<string, string> Stub = new()
    {
        ["Unity.Collections"] = "namespace Unity.Collections { public struct NativeList<T> where T : unmanaged {} public struct NativeHashMap<K,V> where K : unmanaged where V : unmanaged {} public struct NativeParallelHashMap<K,V> where K : unmanaged where V : unmanaged {} public struct NativeParallelMultiHashMap<K,V> where K : unmanaged where V : unmanaged {} public struct NativeHashSet<T> where T : unmanaged {} public struct NativeQueue<T> where T : unmanaged {} public struct NativeReference<T> where T : unmanaged {} public struct NativeBitArray {} public struct FixedString32Bytes {} public struct FixedString64Bytes {} public struct FixedString128Bytes {} public struct FixedString512Bytes {} public struct FixedList32Bytes<T> where T : unmanaged {} public struct FixedList64Bytes<T> where T : unmanaged {} public struct FixedList128Bytes<T> where T : unmanaged {} public struct FixedList512Bytes<T> where T : unmanaged {} public struct FixedList4096Bytes<T> where T : unmanaged {} public static class AllocatorManager { public struct AllocatorHandle {} } public class GenerateTestsForBurstCompatibilityAttribute : System.Attribute {} } namespace Unity.Collections.LowLevel.Unsafe { public struct UnsafeList<T> where T : unmanaged {} public struct UnsafeHashMap<K,V> where K : unmanaged where V : unmanaged {} public struct UnsafeParallelHashMap<K,V> where K : unmanaged where V : unmanaged {} public struct UnsafeParallelMultiHashMap<K,V> where K : unmanaged where V : unmanaged {} public struct UnsafeBitArray {} public struct UnsafeAtomicCounter32 {} public struct UnsafeAtomicCounter64 {} public struct UnsafeText {} public struct UnsafeAppendBuffer {} }",
        ["Unity.Burst"] = "namespace Unity.Burst { public class BurstCompileAttribute : System.Attribute { public BurstCompileAttribute() {} public bool DisableSafetyChecks, Debug, CompileSynchronously, DisableDirectCall; public object FloatMode, FloatPrecision; } public class NoAliasAttribute : System.Attribute {} public class BurstDiscardAttribute : System.Attribute {} public struct FunctionPointer<T> {} public struct SharedStatic<T> where T : unmanaged {} } namespace Unity.Burst.Intrinsics { public struct v128 {} public struct v256 {} } namespace Unity.Burst.CompilerServices { public class IgnoreWarningAttribute : System.Attribute { public IgnoreWarningAttribute(int i) {} } }",
        ["Unity.ugui"] = "namespace UnityEngine.EventSystems { public abstract class UIBehaviour : UnityEngine.MonoBehaviour {} public class BaseEventData {} public class PointerEventData : BaseEventData {} public class AxisEventData : BaseEventData {} public class ExtendedPointerEventData {} public interface IEventSystemHandler {} public interface IPointerClickHandler : IEventSystemHandler {} public interface ISubmitHandler : IEventSystemHandler {} public interface ISelectHandler : IEventSystemHandler {} public interface IPointerEnterHandler : IEventSystemHandler {} public interface IPointerExitHandler : IEventSystemHandler {} public class EventSystem : UIBehaviour {} public abstract class BaseInputModule : UIBehaviour {} public class BaseInput : UIBehaviour {} public abstract class BaseRaycaster : UIBehaviour {} public struct RaycastResult {} public enum MoveDirection {} } namespace UnityEngine.UI { public abstract class Graphic : UnityEngine.EventSystems.UIBehaviour {} public abstract class MaskableGraphic : Graphic {} public class Text : MaskableGraphic {} public class Image : MaskableGraphic {} public class RawImage : MaskableGraphic {} public class Selectable : UnityEngine.EventSystems.UIBehaviour {} public class Button : Selectable {} public class Toggle : Selectable {} public class Slider : Selectable {} public class Scrollbar : Selectable {} public class ScrollRect : UnityEngine.EventSystems.UIBehaviour {} public class GraphicRaycaster : UnityEngine.EventSystems.BaseRaycaster {} public class CanvasScaler : UnityEngine.EventSystems.UIBehaviour {} public class Navigation {} public interface ICanvasElement {} public class VertexHelper {} }",
        ["Unity.Timeline"] = "namespace UnityEngine.Timeline { public class TrackAsset : UnityEngine.Playables.PlayableAsset { public override UnityEngine.Playables.Playable CreatePlayable(UnityEngine.Playables.PlayableGraph g, UnityEngine.GameObject o) => default; } }",
        ["UnityEngine.TestRunner"] = "namespace UnityEngine.TestTools { public class UnityTestAttribute : NUnit.Framework.CombiningStrategyAttribute { public UnityTestAttribute() : base((NUnit.Framework.Interfaces.ICombiningStrategy)null, null) {} } public static class LogAssert { public static bool ignoreFailingMessages { get; set; } public static void Expect(UnityEngine.LogType t, string m) {} public static void Expect(UnityEngine.LogType t, System.Text.RegularExpressions.Regex m) {} public static void NoUnexpectedReceived() {} } public class UnitySetUpAttribute : System.Attribute {} public class UnityTearDownAttribute : System.Attribute {} }",
        ["UnityEditor.TestRunner"] = "namespace UnityEditor.TestTools { public class RequirePlatformSupportAttribute : System.Attribute {} }",
    };

    // ------------------------------------------------ compiling

    sealed class Built { public MetadataReference Ref; public CSharpCompilation C; }

    static Built Compile(string name, bool editor, Dictionary<string, Built> done, MetadataReference nunit, List<string> report)
    {
        if (done.TryGetValue(name, out var b)) return b; done[name] = null;
        if (!All.TryGetValue(name, out var a))
        {
            if (!Stub.TryGetValue(name, out var code)) return null;
            var sc = CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(code, new CSharpParseOptions(LanguageVersion.CSharp9)) }, Bcl.Append(UE).Concat(name.Contains("TestRunner") && nunit != null ? new[] { nunit } : Array.Empty<MetadataReference>()), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true)); return done[name] = new Built { C = sc, Ref = sc.ToMetadataReference() };
        }
        var defs = Defines(a, editor); if (!(editor ? a.InEditor : a.InPlayer) || !Constrained(a, defs)) return null;
        var refs = new List<MetadataReference>(Bcl); if (!a.NoEngine) { refs.Add(UE); if (editor) refs.Add(UEd); }
        if (a.Precompiled.Contains("nunit.framework.dll") && nunit != null) refs.Add(nunit);
        foreach (var r in a.Refs) { string n = Resolve(r); var d = Compile(n, editor, done, nunit, report); if (d != null) refs.Add(d.Ref); else if (a.Project && !(All.TryGetValue(n, out var known) && !(editor ? known.InEditor : known.InPlayer))) Problem($"{a.Name}.asmdef references '{r}', which is not installed"); }
        var po = new CSharpParseOptions(LanguageVersion.CSharp9, DocumentationMode.None, SourceCodeKind.Regular, defs); var trees = a.Sources.AsParallel().AsOrdered().Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), po, f)).ToArray();
        var c = CSharpCompilation.Create(a.Name, trees, refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: a.Unsafe, warningLevel: 4, specificDiagnosticOptions: new Dictionary<string, ReportDiagnostic> { ["CS1701"] = ReportDiagnostic.Suppress, ["CS1702"] = ReportDiagnostic.Suppress }));
        if (a.Project) Report(c, a, report); return done[name] = new Built { C = c, Ref = c.ToMetadataReference() };
    }

    static void Report(CSharpCompilation c, Asm a, List<string> report)
    {
        var seen = new HashSet<string>(); foreach (var d in c.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning && !d.IsSuppressed).OrderBy(d => d.Location.SourceTree?.FilePath).ThenBy(d => d.Location.SourceSpan.Start)) if (seen.Add(d.ToString())) Problem(d.ToString());
        report.Add($"  {a.Name}: {c.SyntaxTrees.Length} files, {seen.Count} diagnostics");
    }

    // ------------------------------------------------ built-in modules

    /// <summary>Unity removes the types of built-in modules that no package asks for. Finds every engine type the project uses and the module it comes from.</summary>
    static Dictionary<string, string> Homes(string reference)
    {
        string mod = Path.Combine(reference, "Modules"); var home = new Dictionary<string, string>(); if (!Directory.Exists(mod)) return home;
        foreach (var x in Directory.GetDirectories(mod).AsParallel().SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories).Select(f => (d, f))).SelectMany(p => CSharpSyntaxTree.ParseText(File.ReadAllText(p.f), new CSharpParseOptions(LanguageVersion.Preview)).GetRoot().DescendantNodes(n => n is CompilationUnitSyntax || n is BaseNamespaceDeclarationSyntax).Where(n => n is BaseTypeDeclarationSyntax || n is DelegateDeclarationSyntax).Select(n => (key: string.Join(".", n.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(s => s.Name.ToString())) + "." + (n is BaseTypeDeclarationSyntax t ? t.Identifier.Text : ((DelegateDeclarationSyntax)n).Identifier.Text), module: Path.GetFileName(p.d).ToLowerInvariant())))) home[x.key] = x.module; return home;
    }

    static List<string> Modules(IEnumerable<CSharpCompilation> project, Dictionary<string, string> home, HashSet<string> enabled)
    {
        var lines = new List<string>();
        var optional = new HashSet<string>("ai androidjni animation assetbundle audio cloth director hierarchycore imageconversion imgui jsonserialize particlesystem physics physics2d screencapture subsystems terrain terrainphysics tilemap ui uielements unityanalytics unitywebrequest unitywebrequestassetbundle unitywebrequestaudio unitywebrequesttexture unitywebrequestwww vectorgraphics vehicles video vr wind xr accessibility adaptiveperformance".Split(' '));
        var used = new SortedDictionary<string, SortedSet<string>>();
        foreach (var c in project) foreach (var t in c.SyntaxTrees) { var sm = c.GetSemanticModel(t); foreach (var n in t.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>()) { var s = sm.GetSymbolInfo(n).Symbol; var type = s as INamedTypeSymbol ?? s?.ContainingType; while (type?.ContainingType != null) type = type.ContainingType; if (type == null || type.ContainingAssembly?.Name != "UnityEngine") continue; if (home.TryGetValue(type.ContainingNamespace + "." + type.Name, out var m) && optional.Contains(m)) { if (!used.TryGetValue(m, out var l)) used[m] = l = new(); l.Add(type.Name); } } }
        foreach (var kv in used) { bool on = enabled.Contains("com.unity.modules." + kv.Key); lines.Add($"  module {kv.Key}: {(on ? "enabled" : "NOT ENABLED")} ({string.Join(", ", kv.Value.Take(6))}{(kv.Value.Count > 6 ? ", ..." : "")})"); if (!on) Problem($"Packages/manifest.json does not enable com.unity.modules.{kv.Key}"); }
        return lines;
    }

    static int Main(string[] a)
    {
        string root = Path.GetFullPath(a[0]); RefDir = a[1]; string bin = Path.Combine(RefDir, "Projects/CSharp/bin/Release/netstandard2.1"); foreach (var f in Directory.GetFiles(a[2], "*.dll")) Bcl.Add(MetadataReference.CreateFromFile(f)); UE = MetadataReference.CreateFromFile(Path.Combine(bin, "UnityEngine.dll")); UEd = MetadataReference.CreateFromFile(Path.Combine(bin, "UnityEditor.dll"));
        MetadataReference nunit = null; var roots = new List<string>(); foreach (var p in a.Skip(3)) if (p.EndsWith(".dll")) nunit = MetadataReference.CreateFromFile(p); else if (File.Exists(Path.Combine(p, "package.json"))) roots.Add(p); else roots.AddRange(Directory.GetDirectories(p).Where(d => File.Exists(Path.Combine(d, "package.json"))));

        // Installed packages: the manifest plus everything it pulls in. Versions come from the package sources, or from the manifest and dependency lists.
        var info = new Dictionary<string, (string dir, string version, Dictionary<string, string> deps)>(); Dictionary<string, string> Deps(JsonElement e) => e.TryGetProperty("dependencies", out var d) ? d.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString()) : new();
        foreach (var r in roots) { var e = JsonDocument.Parse(File.ReadAllText(Path.Combine(r, "package.json"))).RootElement; info.TryAdd(e.GetProperty("name").GetString(), (r, e.GetProperty("version").GetString(), Deps(e))); }
        var known = new Dictionary<string, string[]> { ["com.unity.modules.uielements"] = new[] { "ui", "imgui", "jsonserialize", "hierarchycore", "physics" }, ["com.unity.modules.video"] = new[] { "audio", "ui", "unitywebrequest" }, ["com.unity.modules.vectorgraphics"] = new[] { "uielements", "imageconversion", "imgui" }, ["com.unity.modules.director"] = new[] { "audio", "animation" }, ["com.unity.modules.subsystems"] = new[] { "jsonserialize" }, ["com.unity.test-framework"] = new[] { "imgui", "jsonserialize" }, ["com.unity.ugui"] = new[] { "ui", "imgui" } };
        void Install(string n, string v) { if (Installed.TryGetValue(n, out var old) && Cmp(old, v) >= 0) return; Installed[n] = info.TryGetValue(n, out var i) ? i.version : v; if (i.deps != null) foreach (var d in i.deps) Install(d.Key, d.Value); if (known.TryGetValue(n, out var k)) foreach (var m in k) Install("com.unity.modules." + m, "1.0.0"); }
        var manifest = Deps(JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "Packages/manifest.json"))).RootElement); foreach (var d in manifest) { Install(d.Key, d.Value); if (info.TryGetValue(d.Key, out var i) && i.version != d.Value) Problem($"the manifest pins {d.Key} {d.Value} but the source given here is {i.version}"); }
        // Two passes, because an .asmref may name an assembly that is found later.
        foreach (var n in Installed.Keys.ToArray()) if (info.TryGetValue(n, out var i)) Discover(i.dir, false); Discover(Path.Combine(root, "Assets"), true);

        var mine = All.Values.Where(x => x.Project).Select(x => x.Name).ToArray(); var home = Task.Run(() => Homes(RefDir)); var built = new List<CSharpCompilation>();
        // The editor and a Windows player see different defines and assemblies, so both are compiled.
        var runs = new[] { true, false }.Select(editor => Task.Run(() => { var done = new Dictionary<string, Built>(); var report = new List<string>(); foreach (var n in mine) { var b = Compile(n, editor, done, nunit, report); if (b != null) lock (built) built.Add(b.C); } return report; })).ToArray(); Task.WaitAll(runs);
        var modules = Modules(built, home.Result, Installed.Keys.ToHashSet()); foreach (var p in Problems) Console.WriteLine(p); for (int i = 0; i < 2; i++) { Console.WriteLine(i == 0 ? "In the editor:" : "In a Windows player:"); foreach (var l in runs[i].Result) Console.WriteLine(l); }
        Console.WriteLine("Built-in modules used:"); foreach (var l in modules) Console.WriteLine(l); Console.WriteLine(Problems.Count == 0 ? "OK" : $"{Problems.Count} problems"); return Problems.Count == 0 ? 0 : 1;
    }
}

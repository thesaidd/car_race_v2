// Compiles the project's assemblies against Unity's own published C# sources, without the Unity editor.
// Usage: UnityCompileCheck <project root> <UnityEngine.dll> <UnityEditor.dll> <graphics repo Packages dir> <inputsystem package dir> <netstandard ref dir> [nunit.framework.dll]
// Package sources are compiled as separate assemblies, so 'internal' members stay invisible to game code. Only diagnostics in the game's files are reported.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp;

static class P
{
    static readonly string[] Engine = { "UNITY_6000", "UNITY_6000_0", "UNITY_6000_3", "UNITY_6000_0_OR_NEWER", "UNITY_6000_1_OR_NEWER", "UNITY_6000_2_OR_NEWER", "UNITY_6000_3_OR_NEWER", "UNITY_2020_1_OR_NEWER", "UNITY_2021_1_OR_NEWER", "UNITY_2021_2_OR_NEWER", "UNITY_2021_3_OR_NEWER", "UNITY_2022_1_OR_NEWER", "UNITY_2022_2_OR_NEWER", "UNITY_2022_3_OR_NEWER", "UNITY_2023_1_OR_NEWER", "UNITY_2023_2_OR_NEWER", "UNITY_2023_3_OR_NEWER", "UNITY_64", "UNITY_STANDALONE", "UNITY_STANDALONE_WIN", "ENABLE_INPUT_SYSTEM", "ENABLE_PHYSICS_MODULE", "ENABLE_UI_TOOLKIT", "NET_STANDARD_2_1", "NET_STANDARD" };
    static List<MetadataReference> refs = new();
    static CSharpCompilation Make(string name, IEnumerable<string> files, bool editor, params MetadataReference[] more)
    {
        var sym = editor ? Engine.Append("UNITY_EDITOR").Append("UNITY_EDITOR_WIN").ToArray() : Engine; var po = new CSharpParseOptions(LanguageVersion.CSharp9, DocumentationMode.None, SourceCodeKind.Regular, sym);
        var trees = files.AsParallel().Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), po, f)).ToArray();
        return CSharpCompilation.Create(name, trees, refs.Concat(more), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, warningLevel: 4));
    }
    static IEnumerable<string> Cs(string dir, params string[] skip) => Directory.Exists(dir) ? Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories).Where(f => !skip.Any(s => f.Replace('\\', '/').Contains(s))) : Array.Empty<string>();
    static int Report(CSharpCompilation c)
    {
        int bad = 0; var seen = new HashSet<string>();
        foreach (var d in c.SyntaxTrees.AsParallel().SelectMany(t => c.GetSemanticModel(t).GetDiagnostics()).Where(d => d.Severity >= DiagnosticSeverity.Warning && !d.IsSuppressed && d.Id is not ("CS1701" or "CS1702")).OrderBy(d => d.Location.SourceTree?.FilePath).ThenBy(d => d.Location.SourceSpan.Start))
        {
            // CS0649: fields filled in by the Unity serializer. Unity suppresses it for [SerializeField].
            string s = d.ToString(); if (seen.Add(s)) { bad++; Console.WriteLine(s); }
        }
        Console.WriteLine($"{c.AssemblyName}: {c.SyntaxTrees.Length} files, {bad} diagnostics"); return bad;
    }
    static int Main(string[] a)
    {
        string root = a[0], gfx = a[3];
        foreach (var f in Directory.GetFiles(a[5], "*.dll")) refs.Add(MetadataReference.CreateFromFile(f));
        refs.Add(MetadataReference.CreateFromFile(a[1])); var ed = MetadataReference.CreateFromFile(a[2]);
        string core = gfx + "/com.unity.render-pipelines.core", hd = gfx + "/com.unity.render-pipelines.high-definition", cfg = gfx + "/com.unity.render-pipelines.high-definition-config";
        var srpc = Make("Unity.RenderPipelines.Core.Runtime", Cs(core + "/Runtime", "/Tests/"), true, ed).ToMetadataReference();
        var conf = Make("Unity.RenderPipelines.HighDefinition.Config.Runtime", Cs(cfg + "/Runtime"), true, srpc, ed).ToMetadataReference();
        var hdrp = Make("Unity.RenderPipelines.HighDefinition.Runtime", Cs(hd + "/Runtime", "/Tests/"), true, srpc, conf, ed).ToMetadataReference();
        var inp = Make("Unity.InputSystem", Cs(a[4], "/Tests/", "/Samples"), true, ed).ToMetadataReference();
        int bad = 0; string s = root + "/Assets/Scripts/";
        var gc = Make("GeceHatti.Core", Cs(s + "Core"), true); bad += Report(gc); var gcr = gc.ToMetadataReference();
        var game = Make("GeceHatti.Game", Cs(s + "Game"), true, gcr, srpc, hdrp, inp, ed); bad += Report(game);
        var player = Make("GeceHatti.Game", Cs(s + "Game"), false, gcr, srpc, hdrp, inp); Console.Write("player build defines: "); bad += Report(player);
        var editor = Make("GeceHatti.Editor", Cs(root + "/Assets/Editor"), true, gcr, game.ToMetadataReference(), srpc, hdrp, inp, ed); bad += Report(editor);
        if (a.Length > 6)
        {
            // The Unity test framework is not published as source here, so the one attribute the tests use is stubbed.
            var nunit = MetadataReference.CreateFromFile(a[6]); var po = new CSharpParseOptions(LanguageVersion.CSharp9); var stub = CSharpCompilation.Create("UnityEngine.TestRunner", new[] { CSharpSyntaxTree.ParseText("namespace UnityEngine.TestTools { public class UnityTestAttribute : NUnit.Framework.CombiningStrategyAttribute { public UnityTestAttribute() : base((NUnit.Framework.Interfaces.ICombiningStrategy)null, null) { } } }", po) }, refs.Append(nunit), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference();
            bad += Report(Make("GeceHatti.Tests.EditMode", Cs(root + "/Assets/Tests/EditMode"), true, gcr, game.ToMetadataReference(), editor.ToMetadataReference(), srpc, hdrp, inp, ed, nunit, stub)); bad += Report(Make("GeceHatti.Tests.PlayMode", Cs(root + "/Assets/Tests/PlayMode"), true, gcr, game.ToMetadataReference(), inp, nunit, stub));
        }
        Console.WriteLine(bad == 0 ? "OK" : $"{bad} diagnostics"); return bad == 0 ? 0 : 1;
    }
}
